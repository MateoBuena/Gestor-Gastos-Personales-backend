using System.ComponentModel.DataAnnotations;
using Backend.Models;

namespace Backend.DTOs.Movimientos;

// El propietario se obtiene del JWT; todos los filtros son opcionales.
public sealed class ConsultarMovimientosRequest
{
    // Rango de fechas inclusivo.
    public DateOnly? FechaDesde { get; init; }
    public DateOnly? FechaHasta { get; init; }

    // Filtros por tipo y categoría, incluidas las categorías archivadas.
    [EnumDataType(typeof(TipoMovimiento), ErrorMessage = "El tipo de movimiento no es válido.")]
    public TipoMovimiento? Type { get; init; }
    public Guid? CategoryId { get; init; }

    // Parámetros de paginación.
    [Range(1, int.MaxValue, ErrorMessage = "La página debe ser mayor o igual a 1.")]
    public int Pagina { get; init; } = 1;

    [Range(1, 100, ErrorMessage = "El tamaño de página debe estar entre 1 y 100.")]
    public int TamanioPagina { get; init; } = 20;
}
