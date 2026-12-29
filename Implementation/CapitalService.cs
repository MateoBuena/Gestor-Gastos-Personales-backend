using Backend.Data;
using Backend.DTOs.Capital;
using Backend.Interfaces;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Implementation;

public sealed class CapitalService(ApplicationDbContext db, IUsuarioActual usuarioActual) : ICapitalService
{
    public async Task<CapitalResponse> ObtenerAsync(CancellationToken ct)
    {
        // El propietario se filtra explícitamente además del filtro global.
        var usuarioId = usuarioActual.RequerirId();

        // Una sola agregación SQL evita dos consultas. Incluye todos los movimientos,
        // sin filtrar por período, categorías archivadas ni paginación, y sin cotizaciones.
        var capital = await db.Movimientos.AsNoTracking()
            .Where(m => m.UserId == usuarioId)
            .Select(m => (decimal?)(m.Type == TipoMovimiento.Ingreso ? m.ImporteArs : -m.ImporteArs))
            .SumAsync(ct);

        // Sin movimientos ni saldo inicial el capital es cero; un saldo negativo se conserva.
        return new CapitalResponse(capital ?? 0m);
    }
}
