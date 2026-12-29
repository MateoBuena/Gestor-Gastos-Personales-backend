using Backend.DTOs.Auth;
using Backend.Interfaces;
using Backend.Models.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

// Capa HTTP: valida contratos y traduce resultados; delega la lógica de negocio.
[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    public AuthController(IAuthService auth) => _auth = auth;

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Registrar(
        [FromBody] RegistroRequest request, CancellationToken cancellationToken)
    {
        var resultado = await _auth.RegistrarAsync(request, cancellationToken);
        return resultado.Estado switch
        {
            EstadoOperacion.Exito => StatusCode(StatusCodes.Status201Created),
            EstadoOperacion.Validacion => ValidationProblem(new ValidationProblemDetails(resultado.Errores!)
            { Status = StatusCodes.Status400BadRequest }),
            EstadoOperacion.Conflicto => Conflict(new ValidationProblemDetails(resultado.Errores!)
            {
                Status = StatusCodes.Status409Conflict,
                Title = "El correo electrónico ya está registrado."
            }),
            _ => Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var resultado = await _auth.IniciarSesionAsync(request);
        return resultado.Estado switch
        {
            EstadoOperacion.Exito => Ok(resultado.Datos),
            EstadoOperacion.NoAutorizado => Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Correo o contraseña incorrectos"
            }),
            _ => Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }

    [Authorize]
    [HttpGet("me")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Me()
    {
        // El servicio resuelve la identidad a partir de la sesión validada.
        var usuario = await _auth.ObtenerUsuarioActualAsync();
        return usuario is null ? Unauthorized() : Ok(usuario);
    }
}
