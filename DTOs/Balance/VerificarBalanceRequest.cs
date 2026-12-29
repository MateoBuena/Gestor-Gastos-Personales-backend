using System.ComponentModel.DataAnnotations;

namespace Backend.DTOs.Balance;

// El propietario se obtiene del JWT; esta solicitud no persiste datos.
public sealed class VerificarBalanceRequest
{
    [Required(ErrorMessage = "Indicá la fecha de corte.")]
    public DateOnly? FechaCorte { get; init; }

    // Nullable distingue un saldo cero de uno omitido; se permiten saldos negativos.
    [Required(ErrorMessage = "Ingresá el saldo real en ARS.")]
    public decimal? SaldoRealArs { get; init; }
}
