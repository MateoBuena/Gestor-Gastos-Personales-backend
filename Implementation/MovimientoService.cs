using System.Data;
using System.Linq.Expressions;
using Backend.Data;
using Backend.DTOs.Movimientos;
using Backend.Interfaces;
using Backend.Models;
using Backend.Models.Results;
using Backend.Models.Conversion;
using Microsoft.EntityFrameworkCore;

namespace Backend.Implementation;

// Registra, consulta, actualiza y elimina movimientos del usuario autenticado.
public sealed class MovimientoService(
    ApplicationDbContext db,
    IUsuarioActual usuarioActual,
    IConversionService conversion,
    TimeProvider clock,
    TimeZoneInfo zone) : IMovimientoService
{
    public async Task<ResultadoOperacion<MovimientoResponse>> CrearAsync(
        CrearMovimientoRequest request, CancellationToken cancellationToken)
    {
        // HU04: obtiene el propietario del JWT validado y comprueba los datos recibidos.
        var uid = usuarioActual.RequerirId();
        var errores = ValidarDatosMovimiento(request.Type, request.ImporteOriginal, request.Moneda, request.Fecha, request.Descripcion);
        if (errores.Count > 0)
            return new(EstadoOperacion.Validacion, Errores: errores);

        // HU04: comprueba la propiedad y elegibilidad sin revelar categorías ajenas.
        var categoria = await db.Categorias.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == request.CategoryId && c.UserId == uid, cancellationToken);
        if (categoria is null)
            errores["CategoryId"] = ["La categoría seleccionada no es válida."];
        else if (categoria.IsArchived)
            errores["CategoryId"] = ["La categoría seleccionada está archivada."];
        else if (categoria.Type != request.Type)
            errores["CategoryId"] = ["La categoría no corresponde al tipo de movimiento."];
        if (errores.Count > 0)
            return new(EstadoOperacion.Validacion, Errores: errores);

        // HU09: calcula la conversión en el servicio compartido sin confiar en valores del cliente.
        var resultado = await conversion.ConvertirAsync(request.ImporteOriginal, request.Moneda, cancellationToken);
        if (resultado.Estado != EstadoOperacion.Exito)
            return new(resultado.Estado, Errores: resultado.Errores);

        // Mantiene el bloqueo de la categoría hasta confirmar la creación, sin esperar la conversión dentro de la transacción.
        await using var transaccion = await db.Database.BeginTransactionAsync(cancellationToken);
        categoria = await db.Categorias
            .FromSqlInterpolated($"SELECT * FROM \"Categorias\" WHERE \"Id\" = {request.CategoryId} AND \"UserId\" = {uid} FOR SHARE")
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        if (categoria is null)
            errores["CategoryId"] = ["La categoría seleccionada no es válida."];
        else if (categoria.IsArchived)
            errores["CategoryId"] = ["La categoría seleccionada está archivada."];
        else if (categoria.Type != request.Type)
            errores["CategoryId"] = ["La categoría no corresponde al tipo de movimiento."];
        // Al salir sin confirmar, la transacción se revierte y libera el bloqueo automáticamente.
        if (errores.Count > 0)
            return new(EstadoOperacion.Validacion, Errores: errores);

        var datos = resultado.Datos!;
        var ahora = clock.GetUtcNow().UtcDateTime;
        var movimiento = new Movimiento
        {
            UserId = uid,
            CategoryId = categoria!.Id,
            Type = request.Type,
            Fecha = request.Fecha!.Value,
            Descripcion = string.IsNullOrWhiteSpace(request.Descripcion) ? null : request.Descripcion.Trim(),
            ImporteOriginal = datos.ImporteOriginal,
            Moneda = datos.Moneda,
            ImporteArs = datos.ImporteArs,
            CotizacionAplicada = datos.CotizacionAplicada,
            FechaActualizacionFuenteUtc = datos.FechaActualizacionFuenteUtc,
            ConvertidoEnUtc = datos.ConvertidoEnUtc,
            CreatedAtUtc = ahora,
            UpdatedAtUtc = ahora
        };

        // HU04: guarda el movimiento y devuelve los valores persistidos.
        db.Movimientos.Add(movimiento);
        await db.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
        return new(EstadoOperacion.Exito, new MovimientoResponse(
            movimiento.Id,
            movimiento.Type,
            movimiento.CategoryId,
            categoria.Name,
            movimiento.Fecha,
            movimiento.Descripcion,
            movimiento.ImporteOriginal,
            movimiento.Moneda,
            movimiento.ImporteArs,
            movimiento.CotizacionAplicada,
            movimiento.FechaActualizacionFuenteUtc,
            movimiento.ConvertidoEnUtc,
            movimiento.CreatedAtUtc,
            movimiento.UpdatedAtUtc));
    }
    // Valida los datos comunes de creación y actualización según el día de Buenos Aires.
    private Dictionary<string, string[]> ValidarDatosMovimiento(TipoMovimiento type, decimal importeOriginal,
        ModalidadMoneda moneda, DateOnly? fecha, string? descripcion)
    {
        var errores = new Dictionary<string, string[]>();
        if (!Enum.IsDefined(type))
            errores["Type"] = ["El tipo de movimiento no es válido."];
        if (!Enum.IsDefined(moneda))
            errores["Moneda"] = ["La moneda seleccionada no es válida."];
        if (!LimitesMonetarios.EsImporteValido(importeOriginal))
            errores["ImporteOriginal"] = ["El importe debe ser positivo, estar dentro del límite y tener como máximo dos decimales."];
        if (descripcion?.Length > 500)
            errores["Descripcion"] = ["La descripción no puede superar los 500 caracteres."];
        var hoy = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
        if (!fecha.HasValue)
            errores["Fecha"] = ["La fecha es obligatoria."];
        else if (fecha.Value > hoy) errores["Fecha"] = ["La fecha no puede ser futura."];
        return errores;
    }

    public async Task<ResultadoOperacion<MovimientoResponse>> ActualizarAsync(
        Guid movimientoId, ActualizarMovimientoRequest request, CancellationToken cancellationToken)
    {
        // Busca únicamente el movimiento del usuario autenticado.
        var uid = usuarioActual.RequerirId();
        var anterior = await db.Movimientos.AsNoTracking().SingleOrDefaultAsync(
            m => m.Id == movimientoId && m.UserId == uid, cancellationToken);
        if (anterior is null)
            return new(EstadoOperacion.NoEncontrado);

        // Comprueba los datos y la categoría, permitiendo conservar una categoría archivada.
        var errores = ValidarDatosMovimiento(request.Type, request.ImporteOriginal, request.Moneda, request.Fecha, request.Descripcion);
        if (errores.Count > 0)
            return new(EstadoOperacion.Validacion, Errores: errores);
        var categoria = await db.Categorias.AsNoTracking().SingleOrDefaultAsync(
            c => c.Id == request.CategoryId && c.UserId == uid, cancellationToken);
        var conservaCategoria = request.CategoryId == anterior.CategoryId;
        if (categoria is null)
            errores["CategoryId"] = ["La categoría seleccionada no es válida."];
        else if (categoria.Type != request.Type) errores["CategoryId"] = ["La categoría no corresponde al tipo de movimiento."];
        else if (categoria.IsArchived && !conservaCategoria) errores["CategoryId"] = ["La categoría seleccionada está archivada."];
        if (errores.Count > 0)
            return new(EstadoOperacion.Validacion, Errores: errores);

        // Recalcula solo cuando cambia el importe o la moneda, antes de escribir.
        ResultadoConversion datos;
        if (request.ImporteOriginal != anterior.ImporteOriginal || request.Moneda != anterior.Moneda)
        {
            var resultado = await conversion.ConvertirAsync(request.ImporteOriginal, request.Moneda, cancellationToken);
            if (resultado.Estado != EstadoOperacion.Exito)
                return new(resultado.Estado, Errores: resultado.Errores);
            if (resultado.Datos is null)
                return new(EstadoOperacion.Error);
            datos = resultado.Datos;
        }
        else
            datos = new(anterior.ImporteOriginal, anterior.Moneda, anterior.ImporteArs, anterior.CotizacionAplicada,
                anterior.FechaActualizacionFuenteUtc, anterior.ConvertidoEnUtc);

        // Ajusta la marca a microsegundos y garantiza que avance respecto de la versión leída.
        var ahora = clock.GetUtcNow().UtcDateTime;
        var truncado = new DateTime(ahora.Ticks - ahora.Ticks % 10, DateTimeKind.Utc);
        var siguiente = anterior.UpdatedAtUtc.AddTicks(10);
        var actualizado = truncado > siguiente ? truncado : siguiente;
        var descripcion = string.IsNullOrWhiteSpace(request.Descripcion) ? null : request.Descripcion.Trim();
        var fecha = request.Fecha!.Value;

        // Actualiza atómicamente si la versión y la elegibilidad de la categoría siguen vigentes.
        var filas = await db.Movimientos.Where(m => m.Id == movimientoId && m.UserId == uid && m.UpdatedAtUtc == anterior.UpdatedAtUtc)
            .Where(m => db.Categorias.Any(c => c.Id == request.CategoryId && c.UserId == uid && c.Type == request.Type && (!c.IsArchived || conservaCategoria)))
            .ExecuteUpdateAsync(s => s
                .SetProperty(m => m.Type, request.Type)
                .SetProperty(m => m.CategoryId, request.CategoryId)
                .SetProperty(m => m.Fecha, fecha)
                .SetProperty(m => m.Descripcion, descripcion)
                .SetProperty(m => m.ImporteOriginal, datos.ImporteOriginal)
                .SetProperty(m => m.Moneda, datos.Moneda)
                .SetProperty(m => m.ImporteArs, datos.ImporteArs)
                .SetProperty(m => m.CotizacionAplicada, datos.CotizacionAplicada)
                .SetProperty(m => m.FechaActualizacionFuenteUtc, datos.FechaActualizacionFuenteUtc)
                .SetProperty(m => m.ConvertidoEnUtc, datos.ConvertidoEnUtc)
                .SetProperty(m => m.UpdatedAtUtc, actualizado), cancellationToken);

        // Distingue un conflicto de una eliminación y devuelve los valores guardados.
        if (filas == 0)
            return new(await db.Movimientos.AnyAsync(m => m.Id == movimientoId && m.UserId == uid, cancellationToken)
                ? EstadoOperacion.Conflicto : EstadoOperacion.NoEncontrado);
        return new(EstadoOperacion.Exito, new MovimientoResponse(
            movimientoId,
            request.Type,
            request.CategoryId,
            categoria!.Name,
            fecha,
            descripcion,
            datos.ImporteOriginal,
            datos.Moneda,
            datos.ImporteArs,
            datos.CotizacionAplicada,
            datos.FechaActualizacionFuenteUtc,
            datos.ConvertidoEnUtc,
            anterior.CreatedAtUtc,
            actualizado));
    }
    public async Task<EstadoOperacion> EliminarAsync(Guid movimientoId, CancellationToken cancellationToken)
    {
        // Obtiene el propietario a partir del JWT validado.
        var usuarioId = usuarioActual.RequerirId();

        // Una única DELETE elimina solo el movimiento propio; la categoría permanece intacta.
        // No se recotiza ni se realizan ajustes sobre otros registros.
        var filas = await db.Movimientos
            .Where(m => m.Id == movimientoId && m.UserId == usuarioId)
            .ExecuteDeleteAsync(cancellationToken);
        return filas == 1 ? EstadoOperacion.Exito : EstadoOperacion.NoEncontrado;
    }

    // Conserva en la respuesta los valores y la conversión persistidos.
    private static readonly Expression<Func<Movimiento, MovimientoResponse>> ProyeccionRespuesta = m => new MovimientoResponse(
        m.Id,
        m.Type,
        m.CategoryId,
        m.Category.Name,
        m.Fecha,
        m.Descripcion,
        m.ImporteOriginal,
        m.Moneda,
        m.ImporteArs,
        m.CotizacionAplicada,
        m.FechaActualizacionFuenteUtc,
        m.ConvertidoEnUtc,
        m.CreatedAtUtc,
        m.UpdatedAtUtc);

    // Limita las consultas al usuario autenticado e incluye el historial de categorías archivadas.
    private IQueryable<Movimiento> ConsultaPropia()
    {
        var uid = usuarioActual.RequerirId();
        return db.Movimientos.AsNoTracking().Where(m => m.UserId == uid);
    }

    // Valida los filtros y el desplazamiento de la página.
    private static Dictionary<string, string[]> ValidarConsulta(ConsultarMovimientosRequest request)
    {
        var errores = new Dictionary<string, string[]>();
        if (request.FechaDesde > request.FechaHasta)
            errores["FechaDesde"] = ["La fecha desde no puede ser posterior a la fecha hasta."];
        if (request.Type.HasValue && !Enum.IsDefined(request.Type.Value))
            errores["Type"] = ["El tipo de movimiento no es válido."];
        if (request.CategoryId == Guid.Empty)
            errores["CategoryId"] = ["La categoría seleccionada no es válida."];
        if (request.Pagina < 1)
            errores["Pagina"] = ["La página debe ser mayor o igual a 1."];
        if (request.TamanioPagina is < 1 or > 100)
            errores["TamanioPagina"] = ["El tamaño de página debe estar entre 1 y 100."];
        if (request.Pagina >= 1 && request.TamanioPagina is >= 1 and <= 100 &&
            ((long)request.Pagina - 1) * request.TamanioPagina > int.MaxValue)
            errores["Pagina"] = ["La página solicitada supera el límite permitido."];
        return errores;
    }

    public async Task<ResultadoOperacion<MovimientosPaginadosResponse>> ConsultarAsync(
        ConsultarMovimientosRequest request, CancellationToken cancellationToken)
    {
        var consulta = ConsultaPropia();
        var errores = ValidarConsulta(request);
        if (errores.Count > 0)
            return new(EstadoOperacion.Validacion, Errores: errores);

        // La propiedad de la categoría y los movimientos comparten la misma instantánea.
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);
        if (request.CategoryId.HasValue)
        {
            var uid = usuarioActual.RequerirId();
            var esPropia = await db.Categorias.AsNoTracking()
                .AnyAsync(c => c.Id == request.CategoryId.Value && c.UserId == uid, cancellationToken);
            if (!esPropia)
                return new(EstadoOperacion.NoEncontrado);
        }

        // Combina los filtros; ambos extremos del rango de fechas son inclusivos.
        if (request.FechaDesde.HasValue)
            consulta = consulta.Where(m => m.Fecha >= request.FechaDesde.Value);
        if (request.FechaHasta.HasValue)
            consulta = consulta.Where(m => m.Fecha <= request.FechaHasta.Value);
        if (request.Type.HasValue)
            consulta = consulta.Where(m => m.Type == request.Type.Value);
        if (request.CategoryId.HasValue)
            consulta = consulta.Where(m => m.CategoryId == request.CategoryId.Value);

        // Suma ARS persistidos antes de paginar, sin solicitar otra conversión.
        var totales = await consulta
            .GroupBy(m => 1)
            .Select(g => new
            {
                TotalRegistros = g.LongCount(),
                IngresosArs = g.Sum(m => m.Type == TipoMovimiento.Ingreso ? m.ImporteArs : 0m),
                EgresosArs = g.Sum(m => m.Type == TipoMovimiento.Egreso ? m.ImporteArs : 0m)
            })
            .SingleOrDefaultAsync(cancellationToken);

        // El identificador desempata las fechas para mantener un orden estable.
        var registros = await consulta
            .OrderByDescending(m => m.Fecha)
            .ThenByDescending(m => m.Id)
            .Skip((int)(((long)request.Pagina - 1) * request.TamanioPagina))
            .Take(request.TamanioPagina)
            .Select(ProyeccionRespuesta)
            .ToArrayAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);

        // Una consulta sin movimientos devuelve cantidades y totales en cero.
        var cantidad = totales?.TotalRegistros ?? 0L;
        var ingresos = totales?.IngresosArs ?? 0m;
        var egresos = totales?.EgresosArs ?? 0m;
        return new(EstadoOperacion.Exito, new MovimientosPaginadosResponse(
            Registros: registros,
            Pagina: request.Pagina,
            TamanioPagina: request.TamanioPagina,
            TotalRegistros: cantidad,
            TotalPaginas: cantidad == 0 ? 0L : 1 + (cantidad - 1) / request.TamanioPagina,
            TotalArs: ingresos + egresos,
            IngresosArs: ingresos,
            EgresosArs: egresos,
            ResultadoArs: ingresos - egresos));
    }

    // Obtiene el detalle propio sin recalcular la conversión.
    public Task<MovimientoResponse?> ObtenerPropioPorIdAsync(Guid id, CancellationToken cancellationToken) =>
        ConsultaPropia()
            .Where(m => m.Id == id)
            .Select(ProyeccionRespuesta)
            .SingleOrDefaultAsync(cancellationToken);
}
