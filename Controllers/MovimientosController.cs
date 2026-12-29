using Backend.DTOs.Movimientos;
using Backend.Interfaces;
using Backend.Models.Conversion;
using Backend.Models.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

// Registra, consulta, actualiza y elimina movimientos del usuario autenticado.
[ApiController]
[Authorize]
[Route("api/movimientos")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MovimientosController : ControllerBase
{
    private readonly IMovimientoService _movimientoService;

    public MovimientosController(IMovimientoService movimientoService) => _movimientoService = movimientoService;

    [HttpGet]
    public async Task<IActionResult> Consultar([FromQuery] ConsultarMovimientosRequest request, CancellationToken ct)
    {
        // HU05: el transporte delega filtros y paginación al servicio; el usuario no llega por URL ni por el cuerpo.
        var resultado = await _movimientoService.ConsultarAsync(request, ct);
        if (resultado.Estado == EstadoOperacion.Validacion)
            return ValidationProblem(new ValidationProblemDetails(resultado.Errores ?? new())
            { Status = StatusCodes.Status400BadRequest });

        // HU14: una categoría ajena recibe el mismo 404 que una inexistente.
        if (resultado.Estado == EstadoOperacion.NoEncontrado)
            return NotFound();

        if (resultado.Estado == EstadoOperacion.Exito && resultado.Datos is { } datos)
            return Ok(datos);

        return Problem(statusCode: StatusCodes.Status500InternalServerError);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObtenerPorId(Guid id, CancellationToken ct)
    {
        // HU05: un movimiento ajeno recibe el mismo 404 que uno inexistente.
        var movimiento = await _movimientoService.ObtenerPropioPorIdAsync(id, ct);
        return movimiento is null ? NotFound() : Ok(movimiento);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Actualizar(Guid id, [FromBody] ActualizarMovimientoRequest request, CancellationToken ct)
    {
        try
        {
            // El controlador traduce el resultado del servicio a respuestas HTTP.
            var resultado = await _movimientoService.ActualizarAsync(id, request, ct);
            if (resultado.Estado == EstadoOperacion.Exito && resultado.Datos is { } datos)
                return Ok(datos);
            if (resultado.Estado == EstadoOperacion.Validacion)
                return ValidationProblem(new ValidationProblemDetails(resultado.Errores ?? new())
                { Status = StatusCodes.Status400BadRequest });
            // Un movimiento ajeno recibe el mismo 404 que uno inexistente.
            if (resultado.Estado == EstadoOperacion.NoEncontrado)
                return NotFound();
            if (resultado.Estado == EstadoOperacion.Conflicto)
                return Conflict(new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Los datos cambiaron durante el guardado",
                    Detail = "Volvé a cargar el movimiento para revisar su versión actual"
                });
            return Problem(statusCode: StatusCodes.Status500InternalServerError);
        }
        catch (CotizacionNoDisponibleException)
        {
            // Si falla la cotización, la actualización no modifica el movimiento.
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Cotización no disponible",
                detail: "No se modificó el movimiento. Intentá nuevamente o usá ARS.");
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Eliminar(Guid id, CancellationToken cancellationToken)
    {
        // El servicio obtiene la identidad del JWT y comprueba la propiedad del movimiento.
        // El transporte delega la eliminación y traduce su resultado a HTTP.
        var resultado = await _movimientoService.EliminarAsync(id, cancellationToken);
        // Un movimiento ajeno recibe el mismo 404 que uno inexistente.
        return resultado switch
        {
            EstadoOperacion.Exito => NoContent(),
            EstadoOperacion.NoEncontrado => NotFound(),
            _ => Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CrearMovimientoRequest request, CancellationToken ct)
    {
        try
        {
            // HU04: el servicio valida y guarda el movimiento del usuario autenticado.
            var resultado = await _movimientoService.CrearAsync(request, ct);
            if (resultado.Estado == EstadoOperacion.Validacion)
                return ValidationProblem(new ValidationProblemDetails(resultado.Errores ?? new())
                { Status = StatusCodes.Status400BadRequest });

            if (resultado.Estado == EstadoOperacion.Exito && resultado.Datos is { } datos)
                return StatusCode(StatusCodes.Status201Created, datos);

            return Problem(statusCode: StatusCodes.Status500InternalServerError);
        }
        catch (CotizacionNoDisponibleException)
        {
            // HU09: comunica que no se guardó el movimiento si falta la cotización.
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Cotización no disponible",
                detail: "No se guardó el movimiento. Intentá nuevamente o usá ARS.");
        }
    }
}
