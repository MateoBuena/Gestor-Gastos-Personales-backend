using Backend.Models;

namespace Backend.Implementation;

public static class CategoriasIniciales
{
    public static Categoria[] Crear(Guid userId)
    {
        // Cada usuario recibe nuevas filas; la tabla de categorías no es global.
        (string Nombre, TipoMovimiento Tipo)[] categorias =
        [
            ("Sueldo", TipoMovimiento.Ingreso),
            ("Otros ingresos", TipoMovimiento.Ingreso),
            ("Alimentación", TipoMovimiento.Egreso),
            ("Transporte", TipoMovimiento.Egreso),
            ("Vivienda", TipoMovimiento.Egreso),
            ("Salud", TipoMovimiento.Egreso),
            ("Ocio", TipoMovimiento.Egreso)
        ];

        // Todas las filas comparten el mismo instante de creación y actualización.
        var ahoraUtc = DateTime.UtcNow;
        return categorias.Select(categoria => new Categoria
        {
            UserId = userId,
            Name = categoria.Nombre,
            NormalizedName = Categoria.NormalizarNombre(categoria.Nombre),
            Type = categoria.Tipo,
            IsArchived = false,
            CreatedAtUtc = ahoraUtc,
            UpdatedAtUtc = ahoraUtc
        }).ToArray();
    }
}
