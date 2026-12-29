using System.ComponentModel.DataAnnotations;

namespace Backend.DTOs.Resumen;

/// <summary>
/// Define el intervalo inclusivo para consultar el resumen. El propietario se obtiene
/// del JWT autenticado y no forma parte de los datos de entrada.
/// </summary>
public sealed class ConsultarResumenRequest
{
    /// <summary>Fecha inicial incluida en el resumen.</summary>
    [Required(ErrorMessage = "La fecha desde es obligatoria.")]
    public DateOnly? FechaDesde { get; init; }

    /// <summary>Fecha final incluida en el resumen.</summary>
    [Required(ErrorMessage = "La fecha hasta es obligatoria.")]
    public DateOnly? FechaHasta { get; init; }
}
