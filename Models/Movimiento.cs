namespace Backend.Models;

public sealed class Movimiento
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // El propietario se determina a partir del usuario autenticado mediante JWT.
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;
    public Guid CategoryId { get; set; }
    public Categoria Category { get; set; } = null!;

    // El importe original es positivo; el tipo determina si es ingreso o egreso.
    public TipoMovimiento Type { get; set; }
    public decimal ImporteOriginal { get; set; }
    public ModalidadMoneda Moneda { get; set; }

    // La fecha representa un día, sin hora. El primer movimiento es ordinario.
    public DateOnly Fecha { get; set; }
    public string? Descripcion { get; set; }

    // HU09 conserva la conversión aplicada; los datos de cotización son nulos para ARS.
    public decimal ImporteArs { get; set; }
    public decimal? CotizacionAplicada { get; set; }
    public DateTime? FechaActualizacionFuenteUtc { get; set; }
    public DateTime? ConvertidoEnUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
