using System.IdentityModel.Tokens.Jwt;
using Backend.Interfaces;

namespace Backend.Security;

// Obtiene la identidad únicamente del principal autenticado de la solicitud.
public sealed class UsuarioActual : IUsuarioActual
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public UsuarioActual(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    // El identificador proviene del claim sub, nunca de la URL ni del cuerpo.
    public Guid? Id
    {
        get
        {
            var usuario = _httpContextAccessor.HttpContext?.User;
            if (usuario?.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            var subject = usuario.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            return Guid.TryParse(subject, out var id) && id != Guid.Empty ? id : null;
        }
    }

    // Exige una identidad válida para las operaciones que la necesitan.
    public Guid RequerirId() => Id
        ?? throw new InvalidOperationException("No se encontró un usuario autenticado válido.");
}
