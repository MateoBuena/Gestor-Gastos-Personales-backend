using Backend.DTOs.Auth;
using Backend.Models;

namespace Backend.Interfaces;

// Contrato de emisión de tokens, separado de su implementación criptográfica.
public interface IJwtTokenService
{
    LoginResponse CrearToken(ApplicationUser usuario);
}
