using Backend.Data.Configurations;
using Backend.Interfaces;
using Backend.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Backend.Data;

// Usa Identity para gestionar usuarios con identificadores Guid, sin entidades de roles.
public sealed class ApplicationDbContext : IdentityUserContext<ApplicationUser, Guid>
{
    private readonly IUsuarioActual _usuarioActual;

    // Recibe la configuración y la identidad de la sesión para este contexto.
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IUsuarioActual usuarioActual) : base(options)
    {
        _usuarioActual = usuarioActual;
    }

    private Guid? UsuarioActualId => _usuarioActual.Id;

    // Expone las categorías para consultarlas y modificarlas mediante Entity Framework.
    public DbSet<Categoria> Categorias => Set<Categoria>();

    public DbSet<Movimiento> Movimientos => Set<Movimiento>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Es imprescindible aplicar primero la configuración de Identity.
        base.OnModelCreating(builder);

        // Configura los datos y los índices únicos de los usuarios.
        builder.Entity<ApplicationUser>(user =>
        {
            user.Property(u => u.CreatedAtUtc).IsRequired();
            user.HasIndex(u => u.NormalizedEmail)
                .IsUnique()
                .HasDatabaseName("UX_Users_NormalizedEmail");
            user.HasIndex(u => u.NormalizedUserName)
                .IsUnique()
                .HasDatabaseName("UX_Users_NormalizedUserName");
        });

        // Configura las categorías, su propietario y sus restricciones.
        builder.Entity<Categoria>(categoria =>
        {
            categoria.ToTable("Categorias");
            categoria.HasKey(c => c.Id);

            // Defiende las lecturas por propietario; no garantiza la autorización de escrituras.
            categoria.HasQueryFilter("Propietario", actual => UsuarioActualId != null && actual.UserId == UsuarioActualId);

            // Limita los nombres y almacena el tipo de movimiento como texto.
            categoria.Property(c => c.Name).IsRequired().HasMaxLength(100);
            categoria.Property(c => c.NormalizedName).IsRequired().HasMaxLength(100);
            categoria.Property(c => c.Type).HasConversion<string>().HasMaxLength(16).IsRequired();
            categoria.Property(c => c.IsArchived).HasDefaultValue(false);
            categoria.Property(c => c.CreatedAtUtc).IsRequired();
            categoria.Property(c => c.UpdatedAtUtc).IsRequired();
            // Cada categoría pertenece a un usuario; se restringe el borrado de su propietario.
            categoria.HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Impide nombres normalizados duplicados para el mismo usuario y tipo.
            categoria.HasIndex(c => new { c.UserId, c.Type, c.NormalizedName })
                .IsUnique()
                .HasDatabaseName("UX_Categorias_User_Type_Name");

            // Permite que futuros movimientos referencien la categoría junto con su propietario.
            categoria.HasAlternateKey(c => new { c.UserId, c.Id });
        });

        // HU04: aplica el mapeo de los movimientos.
        builder.ApplyConfiguration(new MovimientoConfiguration());

        // HU03: filtra por el propietario de cada instancia del contexto.
        builder.Entity<Movimiento>().HasQueryFilter("Propietario", movimiento => UsuarioActualId != null && movimiento.UserId == UsuarioActualId);
    }
}
