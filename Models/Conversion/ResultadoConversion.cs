using Backend.Models;

namespace Backend.Models.Conversion;

/// <summary>
/// Resultado de negocio de HU09, utilizado para estimar y guardar la conversión
/// sin modificar la base de datos durante su cálculo.
/// </summary>
public sealed record ResultadoConversion(
    decimal ImporteOriginal,
    ModalidadMoneda Moneda,
    decimal ImporteArs,
    decimal? CotizacionAplicada,
    DateTime? FechaActualizacionFuenteUtc,
    DateTime? ConvertidoEnUtc);
