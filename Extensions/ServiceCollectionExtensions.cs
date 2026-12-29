using System.IdentityModel.Tokens.Jwt;
using Backend.Data;
using Backend.Implementation;
using Backend.Interfaces;
using Backend.Models;
using Backend.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Backend.Extensions;

// Composición del monolito: registra persistencia, casos de uso y seguridad.
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddBackendServices(
        this IServiceCollection services, IConfiguration configuration)
    {
        // Registrar los servicios de la API y las respuestas de error estandarizadas.
        services.AddControllers();
        services.AddOpenApi();
        services.AddProblemDetails();
        /* Facilitar el acceso al usuario autenticado durante cada solicitud. */
        services.AddHttpContextAccessor();
        services.AddScoped<IUsuarioActual, UsuarioActual>();
        services.AddScoped<ICategoriaService, CategoriaService>();

        // Obtener la conexión desde la configuración sin incluir credenciales en el código.
        var connection = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connection))
        {
            throw new InvalidOperationException(
                "Configurá ConnectionStrings:DefaultConnection mediante user-secrets o la variable de entorno ConnectionStrings__DefaultConnection.");
        }

        services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connection));

        // Configurar las reglas de identidad y el bloqueo ante intentos fallidos.
        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 6;
            options.Password.RequireUppercase = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireDigit = true;
            options.Password.RequireNonAlphanumeric = true;
            options.SignIn.RequireConfirmedEmail = false;
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        }).AddEntityFrameworkStores<ApplicationDbContext>();

        // Validar la configuración necesaria para emitir y verificar tokens.
        var jwtOptions = configuration.GetSection("Jwt").Get<JwtOptions>() ?? new();
        if (string.IsNullOrWhiteSpace(jwtOptions.Issuer) || string.IsNullOrWhiteSpace(jwtOptions.Audience))
        {
            throw new InvalidOperationException("Configurá Jwt:Issuer y Jwt:Audience.");
        }
        var signingKey = new SymmetricSecurityKey(jwtOptions.ObtenerClave());
        services.AddSingleton(jwtOptions);
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();

        // Autenticar los tokens y exigir un usuario autenticado por defecto.
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.IncludeErrorDetails = false;
                /* Rechazar tokens que no identifiquen a un usuario válido. */
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        var subject = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                        if (!Guid.TryParse(subject, out var usuarioId) || usuarioId == Guid.Empty)
                        {
                            context.Fail("El token no contiene un identificador de usuario válido.");
                        }

                        return Task.CompletedTask;
                    }
                };
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = signingKey,
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    RequireSignedTokens = true,
                    ClockSkew = TimeSpan.Zero,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
                };
            });
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser()
                .Build();
        });
        /* HU04: calcular las fechas según el reloj y la zona horaria de Buenos Aires. */
        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddSingleton<TimeZoneInfo>(_ => TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires"));

        /* HU09: conectar el proveedor de cotizaciones y el cálculo de conversiones. */
        services.AddHttpClient<ICotizacionService, DolarApiClient>(client =>
        {
            client.BaseAddress = new Uri("https://dolarapi.com/");
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddScoped<IConversionService, ConversionService>();
        services.AddScoped<IMovimientoService, MovimientoService>();
        // HU10: calcular el capital global con los datos guardados en ARS.
        services.AddScoped<ICapitalService, CapitalService>();
        // HU11: resumir el rango inclusivo con los importes persistidos en ARS.
        services.AddScoped<IResumenService, ResumenService>();
        // HU12: agrupar los importes guardados en ARS por fecha.
        services.AddScoped<IEvolucionService, EvolucionService>();
        // HU13: informar los movimientos propios por categoría, tipo y período.
        services.AddScoped<IInformeCategoriasService, InformeCategoriasService>();
        // HU15: comparar el saldo real con los movimientos propios al corte sin persistir.
        services.AddScoped<IBalanceService, BalanceService>();
        return services;
    }
}
