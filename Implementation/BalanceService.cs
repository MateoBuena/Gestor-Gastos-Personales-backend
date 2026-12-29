using Backend.Data;
using Backend.DTOs.Balance;
using Backend.Interfaces;
using Backend.Models;
using Backend.Models.Results;
using Microsoft.EntityFrameworkCore;

namespace Backend.Implementation;

public sealed class BalanceService(ApplicationDbContext db, IUsuarioActual usuarioActual) : IBalanceService
{
    public async Task<ResultadoOperacion<BalanceResponse>> VerificarAsync(
        VerificarBalanceRequest request, CancellationToken cancellationToken)
    {
        var usuarioId = usuarioActual.RequerirId();
        var errores = new Dictionary<string, string[]>();
        if (request.FechaCorte is null)
            errores[nameof(request.FechaCorte)] = ["Indicá la fecha de corte."];
        if (request.SaldoRealArs is null)
            errores[nameof(request.SaldoRealArs)] = ["Ingresá el saldo real en ARS."];
        else if (decimal.Round(request.SaldoRealArs.Value, 2) != request.SaldoRealArs.Value)
            errores[nameof(request.SaldoRealArs)] = ["El saldo real admite hasta dos decimales."];
        if (errores.Count > 0)
            return new(EstadoOperacion.Validacion, Errores: errores);

        var fecha = request.FechaCorte!.Value;
        var saldo = request.SaldoRealArs!.Value;
        try
        {
            // Una sola consulta suma los importes históricos en ARS hasta la fecha inclusive.
            // No se filtran categorías archivadas ni se solicita una nueva cotización.
            var totales = await db.Movimientos.AsNoTracking()
                .Where(m => m.UserId == usuarioId && m.Fecha <= fecha)
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Ingresos = g.Sum(m => m.Type == TipoMovimiento.Ingreso ? m.ImporteArs : 0m),
                    Egresos = g.Sum(m => m.Type == TipoMovimiento.Egreso ? m.ImporteArs : 0m)
                })
                .SingleOrDefaultAsync(cancellationToken);

            var ingresos = totales?.Ingresos ?? 0m;
            var egresos = totales?.Egresos ?? 0m;
            // La diferencia conserva el signo para indicar faltante o excedente.
            var capital = checked(ingresos - egresos);
            var diferencia = checked(saldo - capital);
            return new(EstadoOperacion.Exito, new BalanceResponse(fecha, ingresos, egresos, capital, saldo, diferencia));
        }
        catch (OverflowException)
        {
            return new(EstadoOperacion.Validacion, Errores: new Dictionary<string, string[]>
            {
                [nameof(request.SaldoRealArs)] = ["No se puede calcular el balance con los importes indicados."]
            });
        }
    }
}
