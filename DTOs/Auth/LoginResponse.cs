namespace Backend.DTOs.Auth;

// Conserva los nombres JSON utilizados por Angular.
public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAtUtc,
    UsuarioAutenticadoResponse User);
