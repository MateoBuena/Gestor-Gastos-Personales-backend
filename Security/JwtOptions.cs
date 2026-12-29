namespace Backend.Security;

public sealed class JwtOptions
{
    // Emisor y audiencia son identificadores públicos del token y sus destinatarios.
    public string Issuer { get; init; } = "GestorGastosPersonales.Api";
    public string Audience { get; init; } = "GestorGastosPersonales.Web";

    // Esta clave firma tokens; no es un hash de contraseñas. Su valor Base64
    // debe mantenerse fuera del repositorio y tratarse como un secreto.
    public string SigningKey { get; init; } = string.Empty;

    // El token dura una hora y no se renueva automáticamente.
    public const int DuracionMinutos = 60;

    // Se valida al arrancar: la clave decodificada debe tener al menos 32 bytes.
    public byte[] ObtenerClave()
    {
        if (string.IsNullOrWhiteSpace(SigningKey))
        {
            throw new InvalidOperationException("La clave de firma JWT es obligatoria.");
        }

        byte[] clave;
        try
        {
            clave = Convert.FromBase64String(SigningKey);
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException("La clave de firma JWT debe estar codificada en Base64 válido.", ex);
        }

        if (clave.Length < 32)
        {
            throw new InvalidOperationException("La clave de firma JWT debe tener al menos 32 bytes.");
        }

        return clave;
    }
}
