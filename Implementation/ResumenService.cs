using Backend.Data;
using Backend.DTOs.Resumen;
using Backend.Interfaces;
using Backend.Models;
using Backend.Models.Results;
using Microsoft.EntityFrameworkCore;

namespace Backend.Implementation;

// Calcula el resumen del usuario autenticado con los importes persistidos.
public sealed class ResumenService(ApplicationDbContext db, IUsuarioActual usuarioActual) : IResumenService
{
    public async Task<ResultadoOperacion<ResumenPeriodoResponse>> ConsultarAsync(
        ConsultarResumenRequest request, CancellationToken cancellationToken)
    {
        var uid = usuarioActual.RequerirId();
        var errores = new Dictionary<string, string[]>();
        if (!request.FechaDesde.HasValue)
            errores["FechaDesde"] = ["La fecha desde es obligatoria."];
        if (!request.FechaHasta.HasValue)
            errores["FechaHasta"] = ["La fecha hasta es obligatoria."];
        if (request.FechaDesde.HasValue && request.FechaHasta.HasValue && request.FechaDesde > request.FechaHasta)
            errores["FechaDesde"] = ["La fecha desde no puede ser posterior a la fecha hasta."];
        if (errores.Count > 0)
            return new(EstadoOperacion.Validacion, Errores: errores);

        var desde = request.FechaDesde!.Value;
        var hasta = request.FechaHasta!.Value;
        // Los extremos son inclusivos y los totales se calculan en una sola consulta.
        var totales = await db.Movimientos.AsNoTracking()
            .Where(m => m.UserId == uid && m.Fecha >= desde && m.Fecha <= hasta)
            .GroupBy(m => 1)
            .Select(g => new
            {
                Ingresos = g.Sum(m => m.Type == TipoMovimiento.Ingreso ? m.ImporteArs : 0m),
                Egresos = g.Sum(m => m.Type == TipoMovimiento.Egreso ? m.ImporteArs : 0m),
                Cantidad = g.LongCount()
            })
            .SingleOrDefaultAsync(cancellationToken);

        var ingresos = totales?.Ingresos ?? 0m;
        var egresos = totales?.Egresos ?? 0m;
        return new(EstadoOperacion.Exito, new ResumenPeriodoResponse(
            desde, hasta, ingresos, egresos, ingresos - egresos, totales?.Cantidad ?? 0L));
    }
}
