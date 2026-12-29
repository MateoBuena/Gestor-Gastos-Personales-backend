using Backend.DTOs.Capital;

namespace Backend.Interfaces;

public interface ICapitalService
{
    // El propietario se obtiene del JWT, sin aceptar UserId ni filtros del cliente.
    Task<CapitalResponse> ObtenerAsync(CancellationToken cancellationToken);
}
