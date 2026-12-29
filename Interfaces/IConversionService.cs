using Backend.Models;
using Backend.Models.Conversion;
using Backend.Models.Results;

namespace Backend.Interfaces;

public interface IConversionService
{
    // Comparte la conversión entre la estimación y el guardado de HU09.
    Task<ResultadoOperacion<ResultadoConversion>> ConvertirAsync(
        decimal importeOriginal,
        ModalidadMoneda moneda,
        CancellationToken cancellationToken);
}
