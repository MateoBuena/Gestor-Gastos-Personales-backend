namespace Backend.DTOs.Evolucion;

/// <summary>
/// Evolución para el rango inclusivo indicado, con puntos ordenados por fecha.
/// TotalMovimientos es cero cuando no hay movimientos y la lista de puntos puede estar vacía.
/// </summary>
public sealed record EvolucionResponse(
    DateOnly FechaDesde,
    DateOnly FechaHasta,
    IReadOnlyList<PuntoEvolucionResponse> Puntos,
    long TotalMovimientos);
