using Backend.Models;
using Backend.Models.Conversion;

namespace Backend.Interfaces;

// HU09: separa la consulta HTTP al proveedor de cotizaciones de los casos de uso.
public interface ICotizacionService
{
    Task<CotizacionDolar> ObtenerVentaAsync(ModalidadMoneda moneda, CancellationToken cancellationToken);
}
