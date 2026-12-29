using System.ComponentModel.DataAnnotations;

namespace Backend.DTOs.Auth;

// El inicio de sesión recibe credenciales, no un identificador de propietario.
public sealed class LoginRequest
{
    [Required(ErrorMessage = "Ingresá tu correo electrónico.")]
    [EmailAddress(ErrorMessage = "Ingresá un correo electrónico válido.")]
    [StringLength(256, ErrorMessage = "El correo no puede superar los 256 caracteres.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Ingresá una contraseña.")]
    public string Password { get; init; } = string.Empty;
}

