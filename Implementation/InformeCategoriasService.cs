using Backend.Data;
using Backend.DTOs.Informes;
using Backend.Interfaces;
using Backend.Models.Results;
using Microsoft.EntityFrameworkCore;

namespace Backend.Implementation;

// Agrupa los importes persistidos por categoría para el usuario autenticado.
public sealed class InformeCategoriasService(ApplicationDbContext db, IUsuarioActual usuarioActual) : IInformeCategoriasService
{
    public async Task<ResultadoOperacion<TotalesCategoriasResponse>> ConsultarAsync(
        ConsultarCategoriasRequest request, CancellationToken cancellationToken)
    {
        // Valida el período y el tipo antes de consultar los movimientos.
        var uid = usuarioActual.RequerirId();
        var errores = new Dictionary<string, string[]>();
        if (!request.FechaDesde.HasValue)
            errores["FechaDesde"] = ["La fecha desde es obligatoria."];
        if (!request.FechaHasta.HasValue)
            errores["FechaHasta"] = ["La fecha hasta es obligatoria."];
        if (request.FechaDesde.HasValue && request.FechaHasta.HasValue && request.FechaDesde > request.FechaHasta)
            errores["FechaDesde"] = ["La fecha desde no puede ser posterior a la fecha hasta."];
        if (!request.Type.HasValue || !Enum.IsDefined(request.Type.Value))
            errores["Type"] = ["El tipo de movimiento es obligatorio y debe ser válido."];
        if (errores.Count > 0)
            return new(EstadoOperacion.Validacion, Errores: errores);

        var desde = request.FechaDesde!.Value;
        var hasta = request.FechaHasta!.Value;
        var tipo = request.Type!.Value;

        // Incluye categorías archivadas y ambos extremos del período.
        var agrupados = await db.Movimientos.AsNoTracking()
            .Where(m => m.UserId == uid && m.Fecha >= desde && m.Fecha <= hasta && m.Type == tipo)
            .GroupBy(m => new { m.CategoryId, m.Category.Name, m.Category.IsArchived })
            .Select(g => new { g.Key.CategoryId, CategoryName = g.Key.Name, g.Key.IsArchived, TotalArs = g.Sum(m => m.ImporteArs) })
            .ToListAsync(cancellationToken);

        // Ordena en memoria y calcula porcentajes sobre el total del período.
        var total = agrupados.Sum(g => g.TotalArs);
        if (total == 0m)
            return new(EstadoOperacion.Exito, new TotalesCategoriasResponse(desde, hasta, tipo, 0m, Array.Empty<TotalCategoriaResponse>()));

        var categorias = agrupados.OrderByDescending(g => g.TotalArs)
            .ThenBy(g => g.CategoryName, StringComparer.Ordinal)
            .ThenBy(g => g.CategoryId)
            .Select(g => new TotalCategoriaResponse(g.CategoryId, g.CategoryName, g.IsArchived, g.TotalArs,
                decimal.Round(g.TotalArs / total * 100m, 2, MidpointRounding.AwayFromZero)))
            .ToArray();
        return new(EstadoOperacion.Exito, new TotalesCategoriasResponse(desde, hasta, tipo, total, categorias));
    }
}
