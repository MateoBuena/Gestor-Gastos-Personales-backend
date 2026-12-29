using Backend.DTOs.Cotizaciones;
using Backend.Interfaces;
using Backend.Models.Conversion;
using Backend.Models.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

// HU09: GET privado, sin almacenamiento en caché; ApiController valida el DTO de consulta.
[ApiController]
[Authorize]
[Route("api/cotizaciones")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CotizacionesController : ControllerBase
{
    private readonly IConversionService _conversion;

    public CotizacionesController(IConversionService conversion) => _conversion = conversion;

    [HttpGet]
    public async Task<IActionResult> Estimar(
        [FromQuery] EstimarConversionRequest request, CancellationToken ct)
    {
        try
        {
            // HU09: delega la conversión sin persistir movimientos en la base de datos.
            var resultado = await _conversion.ConvertirAsync(request.ImporteOriginal, request.Moneda, ct);
            // Los errores de validación se devuelven como 400.
            if (resultado.Estado == EstadoOperacion.Validacion)
                return ValidationProblem(new ValidationProblemDetails(resultado.Errores ?? new())
                { Status = StatusCodes.Status400BadRequest });

            // La respuesta 200 identifica el resultado como estimación.
            if (resultado.Estado == EstadoOperacion.Exito && resultado.Datos is { } datos)
                return Ok(new EstimacionConversionResponse(datos.ImporteOriginal, datos.Moneda,
                    datos.ImporteArs, datos.CotizacionAplicada, datos.FechaActualizacionFuenteUtc,
                    datos.ConvertidoEnUtc, EsEstimacion: true));

            // Un resultado inesperado se informa como 500.
            return Problem(statusCode: StatusCodes.Status500InternalServerError);
        }
        catch (CotizacionNoDisponibleException)
        {
            // HU09: informa una alternativa sin divulgar detalles del proveedor.
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Cotización no disponible",
                detail: "Intentá nuevamente más tarde o utilizá ARS.");
        }
    }
}
