using Backend.Data;
using Backend.DTOs.Auth;
using Backend.Interfaces;
using Backend.Models;
using Backend.Models.Results;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Backend.Implementation;

// Lógica de negocio: no utiliza IActionResult, HttpContext ni códigos HTTP.
public sealed class AuthService : IAuthService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IJwtTokenService _tokens;
    private readonly IUsuarioActual _usuarioActual;

    public AuthService(ApplicationDbContext db, UserManager<ApplicationUser> users, IJwtTokenService tokens,
        IUsuarioActual usuarioActual)
    {
        _db = db;
        _users = users;
        _tokens = tokens;
        _usuarioActual = usuarioActual;
    }

    public async Task<ResultadoOperacion<bool>> RegistrarAsync(
        RegistroRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        try
        {
            // Identity guarda internamente: usuario y categorías comparten
            // la transacción y el DbContext de esta petición.
            await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
            var usuario = new ApplicationUser
            {
                Id = Guid.NewGuid(), Email = email, UserName = email,
                CreatedAtUtc = DateTime.UtcNow
            };
            var resultado = await _users.CreateAsync(usuario, request.Password);
            if (!resultado.Succeeded)
            {
                if (resultado.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
                    return CorreoDuplicado();
                var errores = resultado.Errors.GroupBy(e => e.Code)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
                return new(EstadoOperacion.Validacion, Errores: errores);
            }

            // No hay movimientos ni un saldo especial al crear la cuenta.
            _db.Categorias.AddRange(CategoriasIniciales.Crear(usuario.Id));
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(EstadoOperacion.Exito, true);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException postgres
            && postgres.SqlState == PostgresErrorCodes.UniqueViolation
            && postgres.ConstraintName is "UX_Users_NormalizedEmail" or "UX_Users_NormalizedUserName")
        {
            // La transacción ya se descartó; cubre registros concurrentes.
            return CorreoDuplicado();
        }
    }

    public async Task<ResultadoOperacion<LoginResponse>> IniciarSesionAsync(LoginRequest request)
    {
        // La respuesta no revela si el correo existe o está bloqueado.
        var usuario = await _users.FindByEmailAsync(request.Email.Trim());
        if (usuario is null || await _users.IsLockedOutAsync(usuario))
            return new(EstadoOperacion.NoAutorizado);
        if (!await _users.CheckPasswordAsync(usuario, request.Password))
        {
            if (await _users.GetLockoutEnabledAsync(usuario))
                await _users.AccessFailedAsync(usuario);
            return new(EstadoOperacion.NoAutorizado);
        }

        // Un acceso correcto limpia los intentos antes de emitir el token.
        var reinicio = await _users.ResetAccessFailedCountAsync(usuario);
        if (!reinicio.Succeeded) return new(EstadoOperacion.Error);
        return new(EstadoOperacion.Exito, _tokens.CrearToken(usuario));
    }

    public async Task<UsuarioAutenticadoResponse?> ObtenerUsuarioActualAsync()
    {
        /* La identidad de la sesión proviene del token validado de la petición. */
        var id = _usuarioActual.Id;
        if (id is null) return null;

        /* Identity confirma que el usuario de la sesión todavía existe. */
        var usuario = await _users.FindByIdAsync(id.Value.ToString());
        return usuario is null ? null
            : new UsuarioAutenticadoResponse(usuario.Id, usuario.Email ?? string.Empty);
    }

    private static ResultadoOperacion<bool> CorreoDuplicado() => new(
        EstadoOperacion.Conflicto, Errores: new Dictionary<string, string[]>
        {
            ["DuplicateEmail"] = ["Ya existe una cuenta con este correo electrónico."]
        });
}
