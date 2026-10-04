using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Facturacion.Api.Data;
using Facturacion.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Enums como texto en el JSON ("Efectivo", "Emitida"...): la API se entiende sin tabla de códigos
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Swagger con soporte para "Authorize" (Bearer token)
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.ParameterLocation.Header,
        Description = "Pega tu token JWT (sin la palabra 'Bearer')"
    });
    options.AddSecurityRequirement(document => new Microsoft.OpenApi.OpenApiSecurityRequirement
    {
        [new Microsoft.OpenApi.OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

builder.Services.AddDbContext<FacturacionDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<FacturaPdfService>();
builder.Services.AddScoped<FacturaXmlService>();
builder.Services.AddScoped<InventarioService>();
builder.Services.AddScoped<FacturaService>();
builder.Services.AddScoped<CobranzaService>();

// La clave JWT llega por configuración/variable de entorno (Jwt__Key), nunca desde la BD
const string claveJwtDesarrollo = "clave-secreta-de-desarrollo-cambiar-en-produccion-32bytes!";
var claveJwt = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Falta la configuración Jwt:Key.");
if (Encoding.UTF8.GetByteCount(claveJwt) < 32)
    throw new InvalidOperationException("Jwt:Key debe tener al menos 32 bytes.");

// Autenticación JWT
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(claveJwt))
        };
    });

builder.Services.AddAuthorization();

// Render/Cloudflare reenvían la IP real del visitante en X-Forwarded-For; sin esto todos
// los visitantes parecerían venir de la IP del proxy (y compartirían el límite de login)
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1; // solo el último salto, el que agrega el proxy de la plataforma
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Freno a ataques de fuerza bruta: intentos de login por minuto por IP (5; configurable para tests)
var intentosLogin = builder.Configuration.GetValue("Seguridad:IntentosLoginPorMinuto", 5);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", contexto => RateLimitPartition.GetFixedWindowLimiter(
        contexto.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = intentosLogin, Window = TimeSpan.FromMinutes(1) }));
});

// CORS configurable: orígenes permitidos en appsettings (dev + producción)
var orígenesPermitidos = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddPolicy("Angular", policy =>
        policy.WithOrigins(orígenesPermitidos)
              .AllowAnyHeader()
              .AllowAnyMethod()));

QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var app = builder.Build();

// Aplica las migraciones (incluye datos de demostración) al primer arranque
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FacturacionDbContext>();
    await db.Database.MigrateAsync();
    await DemoSeeder.CargarStockInicialAsync(db);
}

if (!app.Environment.IsDevelopment() && claveJwt == claveJwtDesarrollo)
    app.Logger.LogWarning("Jwt:Key usa la clave de desarrollo. Defina la variable de entorno Jwt__Key en producción.");

app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("Angular");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseHttpsRedirection();
app.MapControllers();

app.Run();

public partial class Program { }
