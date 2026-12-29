using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Backend.DTOs.Auth;
using Backend.Interfaces;
using Backend.Models;
using Backend.Security;
using Microsoft.IdentityModel.Tokens;

namespace Backend.Implementation;

// Crea tokens firmados para los usuarios autenticados.
public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions options;
    private readonly SigningCredentials signingCredentials;

    // Prepara la clave y el algoritmo usados para firmar los tokens.
    public JwtTokenService(JwtOptions options)
    {
        this.options = options;
        signingCredentials = new SigningCredentials(
            new SymmetricSecurityKey(options.ObtenerClave()),
            SecurityAlgorithms.HmacSha256);
    }

    // Genera un token con una hora de vigencia y devuelve los datos públicos del usuario.
    public LoginResponse CrearToken(ApplicationUser usuario)
    {
        var ahora = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        var expiracion = ahora.AddMinutes(JwtOptions.DuracionMinutos);

        // Incluye únicamente el identificador y los datos temporales del token.
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(JwtRegisteredClaimNames.Iat, ahora.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64)
        };

        // Firma el token con el emisor y la audiencia configurados.
        var jwt = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims: claims,
            notBefore: ahora.UtcDateTime,
            expires: expiracion.UtcDateTime,
            signingCredentials: signingCredentials);
        var token = new JwtSecurityTokenHandler().WriteToken(jwt);

        // Devuelve el correo por separado, sin incluir credenciales ni secretos.
        return new LoginResponse(token, expiracion, new UsuarioAutenticadoResponse(usuario.Id, usuario.Email ?? string.Empty));
    }
}
