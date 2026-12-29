using Backend.DTOs.Resumen;
using Backend.Interfaces;
using Backend.Models.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

// Consulta el resumen del usuario autenticado sin almacenar la respuesta en caché.
[ApiController]
[Authorize]
[Route("api/resumen")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ResumenController : ControllerBase
{
    private readonly IResumenService _resumenService;

    public ResumenController(IResumenService resumenService) => _resumenService = resumenService;

    [HttpGet]
    public async Task<IActionResult> Consultar([FromQuery] ConsultarResumenRequest request, CancellationToken ct)
    {
        // El servicio valida la consulta y obtiene el resumen del usuario autenticado.
        var resultado = await _resumenService.ConsultarAsync(request, ct);
        if (resultado.Estado == EstadoOperacion.Validacion)
            return ValidationProblem(new ValidationProblemDetails(resultado.Errores ?? new())
            { Status = StatusCodes.Status400BadRequest });

        if (resultado.Estado == EstadoOperacion.Exito && resultado.Datos is { } datos)
            return Ok(datos);

        return Problem(statusCode: StatusCodes.Status500InternalServerError);
    }
}
