using Backend.Models;

namespace Backend.DTOs.Informes;

/// <summary>
/// Totales por categoría para el tipo de movimiento dentro del período indicado.
/// </summary>
public sealed record TotalesCategoriasResponse(
    DateOnly FechaDesde,
    DateOnly FechaHasta,
    TipoMovimiento Type,
    decimal TotalArs,
    IReadOnlyList<TotalCategoriaResponse> Categorias);
