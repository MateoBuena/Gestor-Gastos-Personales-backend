using System.ComponentModel.DataAnnotations;
using Backend.Models;

namespace Backend.DTOs.Movimientos;

public sealed class CrearMovimientoRequest
{
    // Datos principales del movimiento.
    [EnumDataType(typeof(TipoMovimiento))]
    public TipoMovimiento Type { get; init; }

    // Los límites usan cultura invariante, independientemente de la configuración regional del servidor (como es-AR).
    [Range(typeof(decimal), "0.01", "9999999999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "El importe debe estar entre 0,01 y 9999999999999999,99.")]
    public decimal ImporteOriginal { get; init; }

    [EnumDataType(typeof(ModalidadMoneda))]
    public ModalidadMoneda Moneda { get; init; }

    public Guid CategoryId { get; init; }

    // Fecha y descripción proporcionadas por el usuario.
    [Required(ErrorMessage = "La fecha es obligatoria.")]
    public DateOnly? Fecha { get; init; }

    [StringLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
    public string? Descripcion { get; init; }
}
