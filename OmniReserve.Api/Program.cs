using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using OmniReserve.Api.Middlewares;
using OmniReserve.Application;
using OmniReserve.Infrastructure;
using OmniReserve.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// A. Configurar el Rate Limiter
builder.Services.AddRateLimiter(options =>
{
    // Devolver un HTTP 429 cuando el usuario choca con el límite
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Crear la política global
    options.AddFixedWindowLimiter("GlobalLimit", opt =>
    {
        opt.PermitLimit = 100;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0; // Se rechaza inmediatamente el excedente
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

app.Run();

