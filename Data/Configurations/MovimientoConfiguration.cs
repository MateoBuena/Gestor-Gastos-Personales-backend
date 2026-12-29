using Backend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Data.Configurations;

public sealed class MovimientoConfiguration : IEntityTypeConfiguration<Movimiento>
{
    public void Configure(EntityTypeBuilder<Movimiento> builder)
    {
        // HU04 y HU09: restricciones persistentes de importes y valores admitidos.
        builder.ToTable("Movimientos", table =>
        {
            table.HasCheckConstraint("CK_Movimientos_ImporteOriginal", "\"ImporteOriginal\" > 0");
            table.HasCheckConstraint("CK_Movimientos_ImporteArs", "\"ImporteArs\" >= 0");
            table.HasCheckConstraint("CK_Movimientos_Type", "\"Type\" IN ('Ingreso', 'Egreso')");
            table.HasCheckConstraint("CK_Movimientos_Moneda", "\"Moneda\" IN ('ARS', 'USDOficial', 'USDBlue')");
        });

        // HU04: identidad, fecha y datos originales del movimiento.
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Fecha).HasColumnType("date").IsRequired();
        builder.Property(m => m.Descripcion).HasMaxLength(500);
        builder.Property(m => m.Type).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(m => m.Moneda).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(m => m.ImporteOriginal).HasPrecision(18, 2).IsRequired();

        // HU09: importes convertidos y fechas de la cotización aplicada.
        builder.Property(m => m.ImporteArs).HasPrecision(18, 2).IsRequired();
        builder.Property(m => m.CotizacionAplicada).HasPrecision(18, 6);
        builder.Property(m => m.FechaActualizacionFuenteUtc).HasColumnType("timestamp with time zone");
        builder.Property(m => m.ConvertidoEnUtc).HasColumnType("timestamp with time zone");
        builder.Property(m => m.CreatedAtUtc).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(m => m.UpdatedAtUtc).HasColumnType("timestamp with time zone").IsRequired();

        // HU03: el propietario y la categoría deben pertenecer al mismo usuario.
        builder.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(m => m.Category).WithMany()
            .HasForeignKey(m => new { m.UserId, m.CategoryId })
            .HasPrincipalKey(c => new { c.UserId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // HU04: índices para consultas por propietario, fecha y categoría.
        builder.HasIndex(m => new { m.UserId, m.Fecha, m.Id });
        builder.HasIndex(m => new { m.UserId, m.CategoryId });
    }
}
