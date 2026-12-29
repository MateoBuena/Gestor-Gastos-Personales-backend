namespace Backend.DTOs.Resumen;

/// <summary>
/// Resumen para un intervalo de fechas civiles. Los importes expresan los valores
/// en ARS persistidos y el total de movimientos es cero cuando no hay movimientos.
/// </summary>
public sealed record ResumenPeriodoResponse(
    DateOnly FechaDesde,
    DateOnly FechaHasta,
    decimal IngresosArs,
    decimal EgresosArs,
    decimal ResultadoArs,
    long TotalMovimientos);
