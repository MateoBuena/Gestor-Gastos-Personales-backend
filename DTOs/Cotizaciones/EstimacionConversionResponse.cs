using Backend.Models;

namespace Backend.DTOs.Cotizaciones;

// HU09: la estimación es provisional; al guardar se consulta nuevamente la cotización.
public sealed record EstimacionConversionResponse(
    decimal ImporteOriginal,
    ModalidadMoneda Moneda,
    decimal ImporteArs,
    decimal? CotizacionAplicada,
    DateTime? FechaActualizacionFuenteUtc,
    DateTime? ConvertidoEnUtc,
    bool EsEstimacion);
