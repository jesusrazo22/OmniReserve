using System.Text;
using System.Threading.RateLimiting;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using OmniReserve.Api.Middlewares;
using OmniReserve.Application;
using OmniReserve.Infrastructure;
using OmniReserve.Infrastructure.Security;
using Serilog;
using Serilog.Formatting.Compact;

// 1. Inicialización Temprana ("Two-stage initialization") con Serilog
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(new RenderedCompactJsonFormatter())
    .CreateLogger();

try
{
    Log.Information("Iniciando la aplicación web OmniReserve...");

    var builder = WebApplication.CreateBuilder(args);

    // 2. Reemplazar el logger interno de ASP.NET Core con Serilog
    builder.Host.UseSerilog();

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "OmniReserve API",
            Version = "v1",
            Description = "API del Hotel OmniReserve para la gestión de habitaciones y reservas."
        });

        var xmlFilename = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
        options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFilename));

        // 1. Agregar la Definición de Seguridad (El botón Authorize en Swagger UI)
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Ingrese su token JWT válido.\r\n\r\nEjemplo: \"eyJhbGciOiJIUzI1Ni...\""
        });

        // 2. Aplicar el requisito de seguridad globalmente
        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
    });

    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    // Cadenas de conexión para Health Checks (ajusta el nombre si en tu appsettings usas otro)
    var pgConnectionString =
        builder.Configuration.GetConnectionString("OmniReserveDb")
        ?? builder.Configuration.GetConnectionString("DefaultConnection");

    var redisConnectionString =
        builder.Configuration.GetConnectionString("RedisConnection")
        ?? builder.Configuration["Redis:ConnectionString"];

    var healthChecksBuilder = builder.Services.AddHealthChecks();

    if (!string.IsNullOrWhiteSpace(pgConnectionString))
    {
        healthChecksBuilder.AddNpgSql(
            connectionString: pgConnectionString,
            name: "OmniReserve_Postgres",
            tags: ["database", "sql"]);
    }

    if (!string.IsNullOrWhiteSpace(redisConnectionString))
    {
        healthChecksBuilder.AddRedis(
            redisConnectionString: redisConnectionString,
            name: "OmniReserve_Redis",
            tags: ["cache", "redis"]);
    }

    // A. Configurar el Rate Limiter
    builder.Services.AddRateLimiter(options =>
    {
        // Devolver un HTTP 429 cuando el usuario choca con el límite
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        // Política Anterior (Día 21 Actividad)
        options.AddFixedWindowLimiter("GlobalLimit", opt =>
        {
            opt.PermitLimit = 100;
            opt.Window = TimeSpan.FromMinutes(1);
            opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            opt.QueueLimit = 0; // Se rechaza inmediatamente el excedente
        });

        // NUEVA Política Restrictiva (Día 21 Tarea)
        options.AddFixedWindowLimiter("AuthLimit", opt =>
        {
            opt.PermitLimit = 3;
            opt.Window = TimeSpan.FromSeconds(30);
            opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            opt.QueueLimit = 0; // Rechazo absoluto inmediato
        });
    });

    var jwtSettingsSection = builder.Configuration.GetSection(JwtSettings.SectionName);
    var secret = jwtSettingsSection["Secret"];
    var issuer = jwtSettingsSection["Issuer"];
    var audience = jwtSettingsSection["Audience"];

    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret!))
            };
        });

    builder.Services.AddAuthorization();

    var app = builder.Build();

    // 3. Registrar las peticiones HTTP con Serilog
    app.UseSerilogRequestLogging();

    app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseHttpsRedirection();
    app.UseRouting();

    // B. Activar el Middleware de Rate Limiting
    app.UseRateLimiter();

    // Orden estricto: primero autentica, luego autoriza
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
    });

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Terminación inesperada del host de la aplicación.");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
