namespace Backend.DTOs.Evolucion;

/// <summary>
/// Representa una fecha civil con los importes en ARS persistidos para ese día.
/// Los días sin movimientos se expresan con importes en cero.
/// </summary>
public sealed record PuntoEvolucionResponse(
    DateOnly Fecha,
    decimal IngresosArs,
    decimal EgresosArs);
