using Backend.DTOs.Auth;
using Backend.Models.Results;

namespace Backend.Interfaces;

// Casos de uso disponibles para los controllers.
public interface IAuthService
{
    Task<ResultadoOperacion<bool>> RegistrarAsync(RegistroRequest request, CancellationToken cancellationToken);
    Task<ResultadoOperacion<LoginResponse>> IniciarSesionAsync(LoginRequest request);
    // Obtiene la identidad actual desde la sesión validada, sin recibir un identificador de propietario.
    Task<UsuarioAutenticadoResponse?> ObtenerUsuarioActualAsync();
}
