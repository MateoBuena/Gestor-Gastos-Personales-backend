using Backend.Data;
using Backend.DTOs.Categorias;
using Backend.Interfaces;
using Backend.Models;
using Backend.Models.Results;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Backend.Implementation;

// Administra las categorías del usuario de la sesión validada.
public sealed class CategoriaService : ICategoriaService
{
    private readonly ApplicationDbContext _db;
    private readonly IUsuarioActual _usuarioActual;

    // Recibe el contexto de datos y la identidad de la sesión.
    public CategoriaService(ApplicationDbContext db, IUsuarioActual usuarioActual)
    {
        _db = db;
        _usuarioActual = usuarioActual;
    }

    // Refuerza el filtro global con una restricción explícita por propietario.
    private IQueryable<Categoria> ConsultaPropia()
    {
        var usuarioId = _usuarioActual.RequerirId();
        return _db.Categorias.Where(c => c.UserId == usuarioId);
    }

    // Devuelve las categorías propias ordenadas por tipo y nombre.
    public Task<CategoriaResponse[]> ObtenerPropiasAsync(CancellationToken cancellationToken)
    {
        return ConsultaPropia()
            .AsNoTracking()
            .OrderBy(c => c.Type)
            .ThenBy(c => c.Name)
            .Select(c => new CategoriaResponse(c.Id, c.Name, c.Type, c.IsArchived))
            .ToArrayAsync(cancellationToken);
    }

    // Devuelve una categoría propia por identificador, o null si no existe.
    public Task<CategoriaResponse?> ObtenerPropiaPorIdAsync(Guid categoriaId, CancellationToken cancellationToken)
    {
        return ConsultaPropia()
            .AsNoTracking()
            .Where(c => c.Id == categoriaId)
            .Select(c => new CategoriaResponse(c.Id, c.Name, c.Type, c.IsArchived))
            .SingleOrDefaultAsync(cancellationToken);
    }

    // Valida y crea una categoría para el usuario de la sesión.
    public async Task<ResultadoOperacion<CategoriaResponse>> CrearAsync(CrearCategoriaRequest request, CancellationToken cancellationToken)
    {
        var usuarioId = _usuarioActual.RequerirId();
        var errores = ValidarNombre(request.Name);
        if (!Enum.IsDefined(typeof(TipoMovimiento), request.Type))
            errores["Type"] = ["Seleccioná ingreso o egreso."];
        if (errores.Count > 0)
            return new(EstadoOperacion.Validacion, Errores: errores);

        var nombre = request.Name.Trim();
        var normalizado = Categoria.NormalizarNombre(nombre);
        if (await ConsultaPropia().AnyAsync(c => c.Type == request.Type && c.NormalizedName == normalizado, cancellationToken))
            return NombreDuplicado();

        var ahora = DateTime.UtcNow;
        var categoria = new Categoria { UserId = usuarioId, Name = nombre, NormalizedName = normalizado,
            Type = request.Type, IsArchived = false, CreatedAtUtc = ahora, UpdatedAtUtc = ahora };
        _db.Categorias.Add(categoria);
        return await GuardarAsync(categoria, cancellationToken);
    }

    // Renombra una categoría propia sin alterar su identidad ni su tipo.
    public async Task<ResultadoOperacion<CategoriaResponse>> RenombrarAsync(Guid categoriaId, RenombrarCategoriaRequest request, CancellationToken cancellationToken)
    {
        var categoria = await ConsultaPropia().SingleOrDefaultAsync(c => c.Id == categoriaId, cancellationToken);
        if (categoria is null) return new(EstadoOperacion.NoEncontrado);
        var errores = ValidarNombre(request.Name);
        if (errores.Count > 0) return new(EstadoOperacion.Validacion, Errores: errores);
        var nombre = request.Name.Trim();
        var normalizado = Categoria.NormalizarNombre(nombre);
        if (await ConsultaPropia().AnyAsync(c => c.Id != categoriaId && c.Type == categoria.Type && c.NormalizedName == normalizado, cancellationToken))
            return NombreDuplicado();
        categoria.Name = nombre;
        categoria.NormalizedName = normalizado;
        categoria.UpdatedAtUtc = DateTime.UtcNow;
        return await GuardarAsync(categoria, cancellationToken);
    }

    // Archiva de forma idempotente con una actualización restringida al propietario.
    public async Task<EstadoOperacion> ArchivarAsync(Guid categoriaId, CancellationToken cancellationToken)
    {
        var ahora = DateTime.UtcNow;
        var afectadas = await ConsultaPropia().Where(c => c.Id == categoriaId)
            .ExecuteUpdateAsync(c => c.SetProperty(x => x.IsArchived, true).SetProperty(x => x.UpdatedAtUtc, ahora), cancellationToken);
        return afectadas == 1 ? EstadoOperacion.Exito : EstadoOperacion.NoEncontrado;
    }

    // Aplica las mismas reglas de nombre al crear y renombrar.
    private static Dictionary<string, string[]> ValidarNombre(string? nombre)
    {
        var errores = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(nombre)) errores["Name"] = ["Ingresá un nombre."];
        else if (nombre.Length > 100) errores["Name"] = ["El nombre no puede superar los 100 caracteres."];
        return errores;
    }

    // Informa el conflicto también cuando la categoría existente está archivada.
    private static ResultadoOperacion<CategoriaResponse> NombreDuplicado() =>
        new(EstadoOperacion.Conflicto, Errores: new() { ["Name"] = ["Ya existe una categoría con ese nombre para este tipo, incluso si está archivada."] });

    // Traduce conflictos de concurrencia y unicidad detectados al guardar.
    private async Task<ResultadoOperacion<CategoriaResponse>> GuardarAsync(Categoria categoria, CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            // Leer sin tracking para incluir cambios concurrentes, como el archivo de la categoría.
            var actual = await ObtenerPropiaPorIdAsync(categoria.Id, cancellationToken);
            return actual is null
                ? new(EstadoOperacion.NoEncontrado)
                : new(EstadoOperacion.Exito, actual);
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.Entry(categoria).State = EntityState.Detached;
            return new(EstadoOperacion.NoEncontrado);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg &&
            pg.SqlState == PostgresErrorCodes.UniqueViolation && pg.ConstraintName == "UX_Categorias_User_Type_Name")
        {
            _db.Entry(categoria).State = EntityState.Detached;
            return NombreDuplicado();
        }
    }
}
