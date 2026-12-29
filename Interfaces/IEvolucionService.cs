using Backend.DTOs.Evolucion;
using Backend.DTOs.Resumen;
using Backend.Models.Results;

namespace Backend.Interfaces;

/// <summary>
/// Consulta la evolución utilizando el período definido para la HU11.
/// </summary>
public interface IEvolucionService
{
    Task<ResultadoOperacion<EvolucionResponse>> ConsultarAsync(
        ConsultarResumenRequest request,
        CancellationToken cancellationToken);
}
