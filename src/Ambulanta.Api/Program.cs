using System.Text;
using System.Text.Json.Serialization;
using Ambulanta.Api.Infrastructure;
using Ambulanta.Api.Services;
using Ambulanta.Application;
using Ambulanta.Application.Common.Interfaces;
using Ambulanta.Infrastructure;
using Ambulanta.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ── Konfiguracija ───────────────────────────────────────────────────────────
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Sekcija));
var jwt = builder.Configuration.GetSection(JwtOptions.Sekcija).Get<JwtOptions>()
          ?? throw new InvalidOperationException("Nedostaje 'Jwt' sekcija u konfiguraciji.");
if (Encoding.UTF8.GetByteCount(jwt.Key) < 32)
    throw new InvalidOperationException("Jwt:Key mora imati bar 32 bajta (256 bita).");

// ── Slojevi ─────────────────────────────────────────────────────────────────
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<ICurrentUserService, CurrentUserService>();
builder.Services.AddSingleton<ITokenService, JwtTokenService>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// ── Autentifikacija i autorizacija (JWT) ────────────────────────────────────
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false; // claim-ovi ostaju "sub", "email", "role"
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = Claimovi.Email,
            RoleClaimType = Claimovi.Role
        };
    });
builder.Services.AddAuthorization();

// ── Web API ─────────────────────────────────────────────────────────────────
builder.Services
    .AddControllers(o =>
        // Validaciju radi isključivo FluentValidation (MediatR pipeline), ne [Required] iz MVC-a.
        o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Ambulanta API (tema 13 – audit log)", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nalepi samo token (bez reči 'Bearer')."
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Migracije + početni podaci (uloge, korisnici, lekari, lekovi)
await DbSeeder.SeedAsync(app.Services);

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGet("/health", () => Results.Ok("ok")).AllowAnonymous();

app.Logger.LogInformation("Audit režim: {Rezim}", builder.Configuration["Audit:Mode"] ?? "Interceptor");

app.Run();

public partial class Program;
