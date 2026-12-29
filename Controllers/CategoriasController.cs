using Backend.Interfaces;
using Backend.DTOs.Categorias;
using Backend.Models.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Authorize]
[Route("api/categorias")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CategoriasController : ControllerBase
{
    private readonly ICategoriaService _categoriaService;

    public CategoriasController(ICategoriaService categoriaService)
    {
        _categoriaService = categoriaService;
    }

    /* El propietario se obtiene de la sesión validada, nunca del cliente. */
    [HttpGet]
    public async Task<IActionResult> ObtenerPropias(CancellationToken ct)
    {
        return Ok(await _categoriaService.ObtenerPropiasAsync(ct));
    }

    /* Las categorías ajenas y las inexistentes reciben la misma respuesta 404. */
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObtenerPropiaPorId(Guid id, CancellationToken ct)
    {
        var categoria = await _categoriaService.ObtenerPropiaPorIdAsync(id, ct);
        return categoria is null ? NotFound() : Ok(categoria);
    }

    /* El propietario proviene del JWT validado; el request solo admite sus propiedades declaradas. */
    [HttpPost]
    public async Task<IActionResult> Crear(CrearCategoriaRequest request, CancellationToken ct)
    {
        var resultado = await _categoriaService.CrearAsync(request, ct);
        if (resultado.Estado == EstadoOperacion.Exito && resultado.Datos is { } categoria)
            return CreatedAtAction(nameof(ObtenerPropiaPorId), new { id = categoria.Id }, categoria);
        return TraducirError(resultado);
    }

    /* La API recibe únicamente las propiedades declaradas para renombrar. */
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Renombrar(Guid id, RenombrarCategoriaRequest request, CancellationToken ct)
    {
        var resultado = await _categoriaService.RenombrarAsync(id, request, ct);
        if (resultado.Estado == EstadoOperacion.Exito && resultado.Datos is { } categoria)
            return Ok(categoria);
        return TraducirError(resultado);
    }

    [HttpPatch("{id:guid}/archivar")]
    public async Task<IActionResult> Archivar(Guid id, CancellationToken ct)
    {
        var estado = await _categoriaService.ArchivarAsync(id, ct);
        return estado switch
        {
            EstadoOperacion.Exito => NoContent(),
            EstadoOperacion.NoEncontrado => NotFound(),
            _ => StatusCode(500)
        };
    }

    /* El servicio expresa resultados de negocio; la API los traduce a HTTP. */
    private IActionResult TraducirError(ResultadoOperacion<CategoriaResponse> resultado)
    {
        return resultado.Estado switch
        {
            EstadoOperacion.Validacion => ValidationProblem(new ValidationProblemDetails(resultado.Errores ?? new()) { Status = 400 }),
            EstadoOperacion.Conflicto => Conflict(new ValidationProblemDetails(resultado.Errores ?? new()) { Status = 409, Title = "Nombre de categoría duplicado" }),
            EstadoOperacion.NoEncontrado => NotFound(),
            _ => StatusCode(500)
        };
    }
}
