using Backend.DTOs.Resumen;
using Backend.Models.Results;

namespace Backend.Interfaces;

/// <summary>
/// Define el caso de uso de consulta de resúmenes, independiente de HTTP.
/// </summary>
public interface IResumenService
{
    Task<ResultadoOperacion<ResumenPeriodoResponse>> ConsultarAsync(
        ConsultarResumenRequest request,
        CancellationToken cancellationToken);
}
