namespace Backend.DTOs.Informes;

// La identidad de la categoría permite vincular el informe con la futura HU14.
// El estado archivado refleja el estado histórico de la categoría; los totales usan los importes guardados en ARS.
public sealed record TotalCategoriaResponse(
    Guid CategoryId,
    string CategoryName,
    bool IsArchived,
    decimal TotalArs,
    decimal Porcentaje);
