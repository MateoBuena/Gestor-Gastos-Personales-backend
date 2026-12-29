namespace Backend.Interfaces;

// Obtiene la identidad de la sesión validada, nunca de datos ingresados por el usuario.
public interface IUsuarioActual
{
    Guid? Id { get; }

    // Exige una identidad obtenida de la sesión validada.
    Guid RequerirId();
}
