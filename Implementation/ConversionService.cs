using Backend.Interfaces;
using Backend.Models;
using Backend.Models.Conversion;
using Backend.Models.Results;

namespace Backend.Implementation;

// HU09: aplica la misma conversión a la estimación y al guardado.
public sealed class ConversionService(ICotizacionService cotizacionService, TimeProvider clock) : IConversionService
{
    public async Task<ResultadoOperacion<ResultadoConversion>> ConvertirAsync(
        decimal importeOriginal, ModalidadMoneda moneda, CancellationToken cancellationToken)
    {
        // HU09: valida el importe y la modalidad antes de consultar al proveedor.
        if (!LimitesMonetarios.EsImporteValido(importeOriginal))
            return ErrorImporte();

        if (!Enum.IsDefined(moneda))
            return new(EstadoOperacion.Validacion, Errores: new() { ["Moneda"] = ["La moneda seleccionada no es válida."] });

        // Los pesos se conservan sin consultar al proveedor ni generar metadatos de conversión.
        if (moneda == ModalidadMoneda.ARS)
            return new(EstadoOperacion.Exito, new(importeOriginal, moneda, importeOriginal, null, null, null));

        // Para moneda extranjera se consulta la cotización de venta actual; no se usa
        // una fecha del movimiento para seleccionar una cotización histórica.
        var cotizacion = await cotizacionService.ObtenerVentaAsync(moneda, cancellationToken);
        decimal importeArs;
        try
        {
            // El resultado que se devuelve para persistir ya tiene dos decimales.
            importeArs = decimal.Round(importeOriginal * cotizacion.Venta, 2, MidpointRounding.AwayFromZero);
        }
        catch (OverflowException)
        {
            return ErrorImporte();
        }

        // Tanto un desbordamiento como un importe fuera del límite impiden guardarlo.
        if (importeArs > LimitesMonetarios.ImporteMaximo)
            return ErrorImporte();

        // PostgreSQL guarda microsegundos: normalizar ambos instantes mantiene la
        // respuesta consistente con la persistencia y el historial.
        return new(EstadoOperacion.Exito, new(importeOriginal, moneda, importeArs,
            cotizacion.Venta, PrecisionPostgres(cotizacion.FechaActualizacionUtc),
            PrecisionPostgres(clock.GetUtcNow().UtcDateTime)));
    }

    private static DateTime PrecisionPostgres(DateTime instanteUtc) =>
        new(instanteUtc.Ticks - instanteUtc.Ticks % 10, DateTimeKind.Utc);

    // HU09: informa el importe que no puede almacenarse con la precisión admitida.
    private static ResultadoOperacion<ResultadoConversion> ErrorImporte() =>
        new(EstadoOperacion.Validacion, Errores: new() { ["ImporteOriginal"] = ["El importe debe ser válido y no superar el máximo permitido."] });
}
