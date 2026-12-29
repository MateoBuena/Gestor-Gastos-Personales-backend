namespace Backend.DTOs.Movimientos;

// Los totales corresponden a todos los registros filtrados, no solo a la página.
// TotalArs suma ingresos y egresos; ResultadoArs resta egresos a ingresos.
// Estos valores no representan el capital total de la cuenta.
public sealed record MovimientosPaginadosResponse(
    IReadOnlyList<MovimientoResponse> Registros,
    int Pagina,
    int TamanioPagina,
    long TotalRegistros,
    long TotalPaginas,
    decimal TotalArs,
    decimal IngresosArs,
    decimal EgresosArs,
    decimal ResultadoArs);
