using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System.Text;
using FluentValidation;
using Microsoft.OpenApi.Models;
using TecaserTrackr.Api.Data;
using TecaserTrackr.Api.Interfaces;
using TecaserTrackr.Api.Middlewares;
using TecaserTrackr.Api.Models;
using TecaserTrackr.Api.Services;
using TecaserTrackr.Api.Swagger;
using TecaserTrackr.Api.Validators;
using System.Runtime.CompilerServices;
using TecaserTrackr.Api.Controllers;

[assembly: InternalsVisibleTo("TecaserTrackr.Tests")]


var builder = WebApplication.CreateBuilder(args);

// ==================== SERILOG ====================
//Log.Logger = new LoggerConfiguration()
    //.ReadFrom.Configuration(builder.Configuration)
   // .Enrich.FromLogContext()
   // .WriteTo.Console()
    //.WriteTo.File("logs/tecasertrackr-.txt", rollingInterval: RollingInterval.Day)
    //.CreateLogger();

//builder.Host.UseSerilog();
    builder.Logging.ClearProviders();
    builder.Logging.AddConsole();

// ==================== DATABASE & IDENTITY ====================
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<Personne, IdentityRole<Guid>>(options =>
{
    // Lockout
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    // Password policy
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 8;
    options.Password.RequiredUniqueChars = 1;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Token lifespan for password reset
builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
{
    options.TokenLifespan = TimeSpan.FromMinutes(30);
});

// ==================== JWT AUTHENTICATION ====================
var jwtKey = Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] 
    ?? throw new InvalidOperationException("Jwt:Key non configuré"));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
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
        IssuerSigningKey = new SymmetricSecurityKey(jwtKey),
        ClockSkew = TimeSpan.Zero // Pas de tolérance de temps
    };
});

// ==================== CORS ====================
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
        policy.WithOrigins(builder.Configuration["Frontend:BaseUrl"] ?? "http://localhost:4200")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials());
});

// ==================== SERVICES ====================
// Infrastructure
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IPointageService, PointageService>();

builder.Services.AddValidatorsFromAssemblyContaining<CreateProjetDtoValidator>();


// Business Services
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<PointageService>();
builder.Services.AddScoped<AffectationService>();
builder.Services.AddScoped<ImportPointageService>();
builder.Services.AddScoped<ExportPointageService>();

// ==================== CONTROLLERS & VALIDATION ====================
builder.Services.AddControllers();
// Vérifie la santé de l'application
builder.Services.AddHealthChecks()
    .AddDbContextCheck<ApplicationDbContext>(); // Vérifie que la DB est accessible

// ==================== API DOCUMENTATION ====================
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo 
    { 
        Title = "TecaserTrackr API", 
        Version = "v1",
        Description = "API de gestion de pointages et projets",
        Contact = new OpenApiContact
        {
            Name = "TecaserTrackr Support",
            Email = "support@tecasertrackr.com"
        }
        
    });

    // JWT Authentication in Swagger
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = @"JWT Authorization header using the Bearer scheme. 
                      Entrez 'Bearer' [espace] puis votre token.
                      Exemple: 'Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...'",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                },
                Scheme = "oauth2",
                Name = "Bearer",
                In = ParameterLocation.Header
            },
            new List<string>()
        }
    });
    // Support multipart/form-data pour IFormFile
    c.OperationFilter<SwaggerFileOperationFilter>();
});

// ==================== BUILD APP ====================
var app = builder.Build();

// ==================== MIDDLEWARE PIPELINE ====================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "TecaserTrackr API v1");
        c.RoutePrefix = string.Empty; // Swagger à la racine
    });
}

app.UseHttpsRedirection();
app.UseCors("AllowAngular");

// Global error handling middleware
app.UseMiddleware<ErrorHandlingMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// ==================== DATABASE INITIALIZATION ====================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        // Apply migrations
        var context = services.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();

        // Seed data
        await SeedData.Initialize(services);
        
        Log.Information("Base de données initialisée avec succès");
    }
    catch (Exception ex)
    {
        Log.Fatal(ex, "Erreur lors de l'initialisation de la base de données");
        throw;
    }
}
// Endpoint pour accéder au status de santé
app.MapHealthChecks("/health");

Log.Information("Application TecaserTrackr démarrée");

app.Run();


public partial class Program { }
