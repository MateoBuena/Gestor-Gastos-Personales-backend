namespace Backend.Models;

// IdentityUser aporta el hash de la contraseña y los campos de seguridad.
// Guid identifica cada usuario mediante un UUID.
public sealed class ApplicationUser : Microsoft.AspNetCore.Identity.IdentityUser<Guid>
{
    // Registra la fecha de creación en UTC.
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
