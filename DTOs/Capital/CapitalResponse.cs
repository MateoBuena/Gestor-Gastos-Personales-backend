namespace Backend.DTOs.Capital;

/// <summary>
/// Representa el capital global en ARS, sin período ni tratamiento especial del saldo inicial.
/// </summary>
public sealed record CapitalResponse(decimal CapitalTotalArs);
