using Backend.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

// API privada: el propietario se obtiene del JWT y la lógica reside en el servicio.
// El cliente no proporciona filtros ni realiza cálculos.
[ApiController]
[Authorize]
[Route("api/capital")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CapitalController : ControllerBase
{
    private readonly ICapitalService _capitalService;

    public CapitalController(ICapitalService capitalService)
    {
        _capitalService = capitalService;
    }

    [HttpGet]
    public async Task<IActionResult> Obtener(CancellationToken cancellationToken)
    {
        var resultado = await _capitalService.ObtenerAsync(cancellationToken);
        return Ok(resultado);
    }
}
