using System.ComponentModel.DataAnnotations;
using Backend.Models;

namespace Backend.DTOs.Categorias;

public sealed class CrearCategoriaRequest
{
    // Datos permitidos para crear una categoría.
    [Required(ErrorMessage = "Ingresá un nombre.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    public string Name { get; init; } = string.Empty;

    [EnumDataType(typeof(TipoMovimiento), ErrorMessage = "Seleccioná ingreso o egreso.")]
    public TipoMovimiento Type { get; init; }

    // El propietario y las fechas se asignan en el servidor.
}
