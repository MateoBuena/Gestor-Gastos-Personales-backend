using System.ComponentModel.DataAnnotations;
using Backend.Models;

namespace Backend.DTOs.Cotizaciones;

/// <summary>
/// Parámetros de consulta GET para estimar una conversión en HU09 sin persistirla ni indicar una fecha.
/// </summary>
public sealed class EstimarConversionRequest
{
    /// <summary>Importe original que se desea convertir.</summary>
    // Los límites se interpretan con cultura invariante, independientemente de la cultura del sistema (por ejemplo, es-AR).
    [Range(typeof(decimal), "0.01", "9999999999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "El importe original debe estar entre 0,01 y 9999999999999999,99.")]
    public decimal ImporteOriginal { get; init; }

    /// <summary>Moneda del importe original.</summary>
    [EnumDataType(typeof(ModalidadMoneda))]
    public ModalidadMoneda Moneda { get; init; }
}
