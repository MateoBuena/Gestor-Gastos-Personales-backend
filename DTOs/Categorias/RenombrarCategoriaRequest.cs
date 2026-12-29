using System.ComponentModel.DataAnnotations;

namespace Backend.DTOs.Categorias;

// Solo se permite cambiar el nombre; el tipo, propietario y estado de archivo no se modifican.
// El historial conserva el mismo CategoryId.
public sealed class RenombrarCategoriaRequest
{
    [Required(ErrorMessage = "Ingresá un nombre.")]
    [StringLength(100, ErrorMessage = "El nombre admite hasta 100 caracteres.")]
    public string Name { get; init; } = string.Empty;
}
