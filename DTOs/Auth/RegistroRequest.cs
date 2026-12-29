using System.ComponentModel.DataAnnotations;

namespace Backend.DTOs.Auth;

// El contrato de registro solo recibe correo y contraseña; no recibe UserId.
// ApiController aplica estas validaciones antes de procesar la solicitud.
// Identity valida la complejidad de la contraseña y no la guarda en texto plano.
public sealed class RegistroRequest
{
    [Required(ErrorMessage = "Ingresá tu correo electrónico.")]
    [EmailAddress(ErrorMessage = "Ingresá un correo electrónico válido.")]
    [StringLength(256, ErrorMessage = "El correo no puede superar los 256 caracteres.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Ingresá una contraseña.")]
    public string Password { get; init; } = string.Empty;
}
