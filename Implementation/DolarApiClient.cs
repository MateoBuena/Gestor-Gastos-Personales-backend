using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Backend.Interfaces;
using Backend.Models;
using Backend.Models.Conversion;

namespace Backend.Implementation;

// HU09: adapta las respuestas de DolarAPI al contrato interno de cotizaciones.
public sealed class DolarApiClient(HttpClient httpClient, TimeProvider timeProvider) : ICotizacionService
{
    public async Task<CotizacionDolar> ObtenerVentaAsync(ModalidadMoneda moneda, CancellationToken cancellationToken)
    {
        // Cada modalidad admitida determina la casa que debe devolver el proveedor.
        var casa = moneda switch
        {
            ModalidadMoneda.USDOficial => "oficial",
            ModalidadMoneda.USDBlue => "blue",
            _ => throw new ArgumentException("La modalidad de moneda no admite cotización.", nameof(moneda))
        };

        try
        {
            // Consulta la venta en la dirección base configurada por inyección de dependencias.
            // El token permite cancelar tanto la solicitud como la lectura de la respuesta.
            using var response = await httpClient.GetAsync($"v1/dolares/{casa}", cancellationToken);
            response.EnsureSuccessStatusCode();
            var datos = await response.Content.ReadFromJsonAsync<RespuestaDolar>(cancellationToken: cancellationToken);

            // La venta debe ser positiva y caber en decimal(18,6). También se verifica
            // que la respuesta corresponda a la casa y moneda solicitadas, y que su
            // fecha exista y no supere la tolerancia de cinco minutos hacia el futuro.
            if (datos?.Venta is not decimal venta || venta <= 0 ||
                venta > LimitesMonetarios.CotizacionMaxima || decimal.Round(venta, 6) != venta ||
                !string.Equals(datos.Casa, casa, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(datos.Moneda, "USD", StringComparison.OrdinalIgnoreCase) ||
                datos.FechaActualizacion is not DateTimeOffset fecha || fecha == default ||
                fecha > timeProvider.GetUtcNow().AddMinutes(5))
            {
                throw new CotizacionNoDisponibleException();
            }

            // El contrato interno conserva la fecha como UTC.
            return new CotizacionDolar(venta, fecha.UtcDateTime);
        }
        // La cancelación del llamador se propaga; un timeout se trata como indisponibilidad.
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new CotizacionNoDisponibleException(ex);
        }
        // Los errores de red y las respuestas JSON inválidas se traducen al contrato interno.
        catch (Exception ex) when (ex is HttpRequestException or JsonException or NotSupportedException)
        {
            throw new CotizacionNoDisponibleException(ex);
        }
    }

    // HU09: representa únicamente los campos necesarios de la respuesta externa.
    private sealed class RespuestaDolar
    {
        [JsonPropertyName("venta")]
        public decimal? Venta { get; set; }

        [JsonPropertyName("casa")]
        public string? Casa { get; set; }

        [JsonPropertyName("moneda")]
        public string? Moneda { get; set; }

        [JsonPropertyName("fechaActualizacion")]
        public DateTimeOffset? FechaActualizacion { get; set; }
    }
}
