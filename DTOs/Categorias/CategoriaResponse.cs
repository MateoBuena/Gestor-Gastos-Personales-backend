using Backend.Models;

namespace Backend.DTOs.Categorias;

/// <summary>Datos públicos de una categoría.</summary>
/// <param name="Id">Identificador de la categoría.</param>
/// <param name="Name">Nombre de la categoría.</param>
/// <param name="Type">Tipo de movimiento asociado.</param>
/// <param name="IsArchived">Indica si la categoría está archivada.</param>
public sealed record CategoriaResponse(Guid Id, string Name, TipoMovimiento Type, bool IsArchived);
