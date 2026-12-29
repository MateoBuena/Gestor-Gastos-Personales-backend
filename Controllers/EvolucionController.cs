using Backend.DTOs.Resumen;
using Backend.Interfaces;
using Backend.Models.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

// Consulta la evolución del usuario autenticado sin almacenar la respuesta en caché.
[ApiController]
[Authorize]
[Route("api/evolucion")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class EvolucionController : ControllerBase
{
    private readonly IEvolucionService _evolucionService;

    public EvolucionController(IEvolucionService evolucionService) => _evolucionService = evolucionService;

    [HttpGet]
    public async Task<IActionResult> Consultar([FromQuery] ConsultarResumenRequest request, CancellationToken ct)
    {
        // El servicio valida la consulta y obtiene la evolución del usuario autenticado.
        var resultado = await _evolucionService.ConsultarAsync(request, ct);
        if (resultado.Estado == EstadoOperacion.Validacion)
            return ValidationProblem(new ValidationProblemDetails(resultado.Errores ?? new())
            { Status = StatusCodes.Status400BadRequest });

        if (resultado.Estado == EstadoOperacion.Exito && resultado.Datos is { } datos)
            return Ok(datos);

        return Problem(statusCode: StatusCodes.Status500InternalServerError);
    }
}
