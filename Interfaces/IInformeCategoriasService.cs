using Backend.DTOs.Informes;
using Backend.Models.Results;

namespace Backend.Interfaces;

/// <summary>
/// Define el caso de uso para consultar los totales por categoría.
/// </summary>
public interface IInformeCategoriasService
{
    Task<ResultadoOperacion<TotalesCategoriasResponse>> ConsultarAsync(
        ConsultarCategoriasRequest request, CancellationToken cancellationToken);
}
