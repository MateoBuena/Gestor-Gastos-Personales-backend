namespace Backend.DTOs.Auth;

// Datos públicos de la cuenta, sin hashes ni campos internos de Identity.
public sealed record UsuarioAutenticadoResponse(Guid Id, string Email);
