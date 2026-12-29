using Backend.DTOs.Balance;
using Backend.Models.Results;

namespace Backend.Interfaces;

/// <summary>
/// Define el caso de uso para verificar el balance.
/// </summary>
public interface IBalanceService
{
    /// <summary>
    /// Verifica el balance solicitado y devuelve el resultado de la operación.
    /// </summary>
    Task<ResultadoOperacion<BalanceResponse>> VerificarAsync(
        VerificarBalanceRequest request,
        CancellationToken cancellationToken);
}
