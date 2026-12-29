namespace Backend.Models.Results;

// Estados de negocio sin dependencias HTTP; el controller decide la respuesta.
public enum EstadoOperacion
{
    Exito, Validacion, Conflicto, NoAutorizado, Error,
    // Recurso no encontrado; el controller responde 404 sin revelar su propiedad.
    NoEncontrado
}

public sealed record ResultadoOperacion<T>(EstadoOperacion Estado,
    T? Datos = default, Dictionary<string, string[]>? Errores = null);
