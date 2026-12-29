namespace Backend.DTOs.Balance;

/// <summary>
/// Componentes del cálculo del balance para consulta; no se persisten.
/// </summary>
public sealed record BalanceResponse(
    DateOnly FechaCorte,
    decimal IngresosArs,
    decimal EgresosArs,
    decimal CapitalRegistradoArs,
    decimal SaldoRealArs,
    decimal DiferenciaArs);
