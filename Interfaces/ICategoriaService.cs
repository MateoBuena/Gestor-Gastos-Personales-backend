using Backend.DTOs.Categorias;
using Backend.Models.Results;

namespace Backend.Interfaces;

/* Consulta las categorías del propietario obtenido de la sesión validada. */
public interface ICategoriaService
{
    /* Obtiene las categorías propias. */
    Task<CategoriaResponse[]> ObtenerPropiasAsync(CancellationToken cancellationToken);

    /* Obtiene una categoría propia por su identificador, o null si no existe. */
    Task<CategoriaResponse?> ObtenerPropiaPorIdAsync(Guid categoriaId, CancellationToken cancellationToken);

    /* Crea una categoría para el propietario obtenido del JWT validado. */
    Task<ResultadoOperacion<CategoriaResponse>> CrearAsync(CrearCategoriaRequest request, CancellationToken cancellationToken);

    /* Renombra una categoría propia conservando su CategoryId histórico. */
    Task<ResultadoOperacion<CategoriaResponse>> RenombrarAsync(Guid categoriaId, RenombrarCategoriaRequest request, CancellationToken cancellationToken);

    /* Archiva una categoría propia mediante borrado lógico. */
    Task<EstadoOperacion> ArchivarAsync(Guid categoriaId, CancellationToken cancellationToken);
}
