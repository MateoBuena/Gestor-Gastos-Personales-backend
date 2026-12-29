namespace Backend.Models.Conversion;

// Excepción de negocio sin dependencia de HTTP; los controladores la traducen a 503.
// La causa técnica se conserva internamente para diagnóstico.
public sealed class CotizacionNoDisponibleException : Exception
{
    public CotizacionNoDisponibleException()
        : base("No se pudo obtener una cotización válida. Intentá nuevamente.")
    {
    }

    public CotizacionNoDisponibleException(Exception innerException)
        : base("No se pudo obtener una cotización válida. Intentá nuevamente.", innerException)
    {
    }
}
