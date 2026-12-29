using Backend.Data;
using Backend.DTOs.Evolucion;
using Backend.DTOs.Resumen;
using Backend.Interfaces;
using Backend.Models;
using Backend.Models.Results;
using Microsoft.EntityFrameworkCore;

namespace Backend.Implementation;

// Calcula la evolución diaria con los importes persistidos del usuario autenticado.
public sealed class EvolucionService(ApplicationDbContext db, IUsuarioActual usuarioActual) : IEvolucionService
{
    public async Task<ResultadoOperacion<EvolucionResponse>> ConsultarAsync(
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
        // Agrupa los movimientos propios por fecha dentro del rango inclusivo.
        var dias = await db.Movimientos.AsNoTracking()
            .Where(m => m.UserId == uid && m.Fecha >= desde && m.Fecha <= hasta)
            .GroupBy(m => m.Fecha)
            .Select(g => new
            {
                Fecha = g.Key,
                Ingresos = g.Sum(m => m.Type == TipoMovimiento.Ingreso ? m.ImporteArs : 0m),
                Egresos = g.Sum(m => m.Type == TipoMovimiento.Egreso ? m.ImporteArs : 0m),
                Cantidad = g.LongCount()
            })
            .ToListAsync(cancellationToken);

        // Completa los días sin movimientos y acumula el total del período.
        var porFecha = dias.ToDictionary(d => d.Fecha);
        var puntos = new List<PuntoEvolucionResponse>();
        long cantidad = 0;
        for (var numeroDia = desde.DayNumber; numeroDia <= hasta.DayNumber; numeroDia++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var fecha = DateOnly.FromDayNumber(numeroDia);
            if (porFecha.TryGetValue(fecha, out var dia))
            {
                puntos.Add(new(fecha, dia.Ingresos, dia.Egresos));
                cantidad += dia.Cantidad;
            }
            else
                puntos.Add(new(fecha, 0m, 0m));
        }

        return new(EstadoOperacion.Exito, new EvolucionResponse(desde, hasta, puntos, cantidad));
    }
}
