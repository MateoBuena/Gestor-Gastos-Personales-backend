using Backend.DTOs.Balance;
using Backend.Interfaces;
using Backend.Models.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

// Consulta de solo lectura: POST evita incluir el saldo en la URL.
// El JWT identifica al usuario y la operación no persiste datos.
[ApiController]
[Authorize]
[Route("api/balance")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BalanceController : ControllerBase
{
    private readonly IBalanceService _balanceService;

    public BalanceController(IBalanceService balanceService) => _balanceService = balanceService;

    [HttpPost("verificar")]
    public async Task<IActionResult> Verificar([FromBody] VerificarBalanceRequest request, CancellationToken ct)
    {
        var resultado = await _balanceService.VerificarAsync(request, ct);
        if (resultado.Estado == EstadoOperacion.Validacion)
            return ValidationProblem(new ValidationProblemDetails(resultado.Errores ?? new())
            { Status = StatusCodes.Status400BadRequest });

        if (resultado.Estado == EstadoOperacion.Exito && resultado.Datos is { } datos)
            return Ok(datos);

        return Problem(statusCode: StatusCodes.Status500InternalServerError);
    }
}
