namespace Backend.Models;

/// <summary>
/// Límites compatibles con las columnas numéricas de la base de datos.
/// </summary>
public static class LimitesMonetarios
{
    // numeric(18,2) admite hasta 16 dígitos enteros y 2 decimales.
    public const decimal ImporteMaximo = 9999999999999999.99m;

    // numeric(18,6) admite hasta 12 dígitos enteros y 6 decimales.
    public const decimal CotizacionMaxima = 999999999999.999999m;

    // Se rechaza la precisión fraccionaria original excesiva en vez de redondearla silenciosamente.
    public static bool EsImporteValido(decimal importe) =>
        importe > 0 && importe <= ImporteMaximo && decimal.Round(importe, 2) == importe;
}
