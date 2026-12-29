using Backend.DTOs.Informes;
using Backend.Interfaces;
using Backend.Models.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

// Consulta los totales por categoría del usuario autenticado sin almacenar la respuesta en caché.
[ApiController]
[Authorize]
[Route("api/informes/categorias")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class InformeCategoriasController : ControllerBase
{
    private readonly IInformeCategoriasService _informeCategoriasService;

    public InformeCategoriasController(IInformeCategoriasService informeCategoriasService) =>
        _informeCategoriasService = informeCategoriasService;

    [HttpGet]
    public async Task<IActionResult> Consultar([FromQuery] ConsultarCategoriasRequest request, CancellationToken ct)
    {
        // El servicio valida la consulta y obtiene los totales del usuario autenticado.
        var resultado = await _informeCategoriasService.ConsultarAsync(request, ct);
        if (resultado.Estado == EstadoOperacion.Validacion)
            return ValidationProblem(new ValidationProblemDetails(resultado.Errores ?? new())
            { Status = StatusCodes.Status400BadRequest });

        if (resultado.Estado == EstadoOperacion.Exito && resultado.Datos is { } datos)
            return Ok(datos);

        return Problem(statusCode: StatusCodes.Status500InternalServerError);
    }
}
