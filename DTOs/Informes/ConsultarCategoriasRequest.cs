using System.ComponentModel.DataAnnotations;
using Backend.Models;

namespace Backend.DTOs.Informes;

// El rango de fechas es inclusivo; el propietario se obtiene del JWT.
public sealed class ConsultarCategoriasRequest
{
    [Required(ErrorMessage = "La fecha desde es obligatoria.")]
    public DateOnly? FechaDesde { get; init; }

    [Required(ErrorMessage = "La fecha hasta es obligatoria.")]
    public DateOnly? FechaHasta { get; init; }

    [Required(ErrorMessage = "El tipo de movimiento es obligatorio.")]
    [EnumDataType(typeof(TipoMovimiento), ErrorMessage = "El tipo de movimiento no es válido.")]
    public TipoMovimiento? Type { get; init; }
}
