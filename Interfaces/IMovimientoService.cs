using Backend.DTOs.Movimientos;
using Backend.Models.Results;

namespace Backend.Interfaces;

/// <summary>
/// Operaciones de movimientos para HU04, HU05, HU06 y HU07. El propietario se obtiene del JWT.
/// </summary>
public interface IMovimientoService
{
    Task<ResultadoOperacion<MovimientoResponse>> CrearAsync(
        CrearMovimientoRequest request,
        CancellationToken cancellationToken);

    Task<ResultadoOperacion<MovimientosPaginadosResponse>> ConsultarAsync(
        ConsultarMovimientosRequest request,
        CancellationToken cancellationToken);

    /// <summary>
    /// Actualiza un movimiento propio. Conserva la conversión salvo que cambien los datos monetarios.
    /// El propietario se obtiene del JWT.
    /// </summary>
    Task<ResultadoOperacion<MovimientoResponse>> ActualizarAsync(
        Guid movimientoId,
        ActualizarMovimientoRequest request,
        CancellationToken cancellationToken);

    /// <summary>
    /// Elimina un movimiento del propietario obtenido del JWT. Devuelve Exito si se elimina
    /// o NoEncontrado si no existe o pertenece a otro usuario.
    /// </summary>
    Task<EstadoOperacion> EliminarAsync(
        Guid movimientoId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Devuelve null si el movimiento no existe o pertenece a otro usuario.
    /// </summary>
    Task<MovimientoResponse?> ObtenerPropioPorIdAsync(
        Guid movimientoId,
        CancellationToken cancellationToken);
}
