using Backend.Models;

namespace Backend.DTOs.Movimientos;

// Respuesta pública sin datos del propietario ni entidades de navegación.
// HU09 expone la conversión final persistida junto con sus datos de cotización.
public sealed record MovimientoResponse(
    Guid Id,
    TipoMovimiento Type,
    Guid CategoryId,
    string CategoryName,
    DateOnly Fecha,
    string? Descripcion,
    decimal ImporteOriginal,
    ModalidadMoneda Moneda,
    decimal ImporteArs,
    decimal? CotizacionAplicada,
    DateTime? FechaActualizacionFuenteUtc,
    DateTime? ConvertidoEnUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
