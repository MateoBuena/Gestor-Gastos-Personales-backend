using Backend.Extensions;

var builder = WebApplication.CreateBuilder(args);

// El punto de entrada compone las capas; no implementa casos de negocio.
builder.Services.AddBackendServices(builder.Configuration);

var app = builder.Build();

// Devolver una respuesta genérica ante errores no controlados.
app.UseExceptionHandler(handler => handler.Run(async context =>
    await Results.Problem(
        statusCode: 500,
        title: "No se pudo completar la operación.",
        detail: "Intentá nuevamente más tarde.").ExecuteAsync(context)));

// Exponer la descripción de la API solo durante el desarrollo.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

// Configurar el procesamiento de solicitudes y los controladores.
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

