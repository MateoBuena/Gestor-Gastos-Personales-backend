namespace Backend.Models;

public enum TipoMovimiento
{
    Ingreso = 1,
    Egreso = 2
}

public sealed class Categoria
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Cada categoría pertenece a un usuario.
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    // Conserva el nombre visible y su versión normalizada para comparaciones.
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public TipoMovimiento Type { get; set; }

    // Permite archivar la categoría sin eliminarla.
    public bool IsArchived { get; set; }

    // Registra las fechas de creación y actualización en UTC.
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public static string NormalizarNombre(string nombre) => nombre.Trim().ToUpperInvariant();
}
