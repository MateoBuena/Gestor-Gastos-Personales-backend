namespace Backend.Models.Conversion;

// El adaptador del proveedor debe validar la cotización de venta y normalizar la fecha a UTC (HU09).
public sealed record CotizacionDolar(decimal Venta, DateTime FechaActualizacionUtc);
