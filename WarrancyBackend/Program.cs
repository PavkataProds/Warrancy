using WarrancyBackend.Repositories;
using WarrancyBackend.Services;
using WarrancyBackend.Data;
using WarrancyBackend.Middleware;
using WarrancyBackend.SupportTicket;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Logging
    .AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning)
    .AddFilter("Microsoft.EntityFrameworkCore.Database.Transaction", LogLevel.Warning)
    .AddFilter("Microsoft.EntityFrameworkCore.Infrastructure", LogLevel.Warning);

// Add services to the container.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo 
    { 
        Title = "Warrancy API", 
        Version = "v1",
        Description = "API for managing warranties, contracts, invoices, and certificates"
    });
    
    // Enable enum string conversion in Swagger
    c.UseInlineDefinitionsForEnums();
});

// Configure Entity Framework Core with SQL Server
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<WarrancyDbContext>(options =>
    options.UseSqlServer(connectionString,
        sqlServerOptionsAction: sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null);
        }));

// Configure JSON serialization options for polymorphic types
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNameCaseInsensitive = true;
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.WriteIndented = false;
});

// Also configure for MVC controllers
builder.Services.Configure<Microsoft.AspNetCore.Mvc.JsonOptions>(options =>
{
    options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.JsonSerializerOptions.WriteIndented = false;
});

// Register repository and service implementations for DI
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
builder.Services.AddScoped<ITemplateRepository, TemplateRepository>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<TemplateService>();
builder.Services.AddScoped<IBlobStorageService, BlobStorageService>();
builder.Services.AddScoped<IStorageUsageService, StorageUsageService>();
builder.Services.AddScoped<IDocumentScanService, DocumentScanService>();
builder.Services.AddScoped<IDocumentClassificationService, DocumentClassificationService>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddSingleton<IPushNotificationService, PushNotificationService>();
builder.Services.AddHostedService<NotificationSchedulerService>();
builder.Services.AddScoped<ISupportEmailService, SmtpSupportEmailService>();
builder.Services.AddScoped<TokenService>();

// Configure JWT authentication using backend-issued tokens only (Entra/CIAM removed)
var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Jwt:Secret is not configured.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "warrancy-backend";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "warrancy-app";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidIssuer              = jwtIssuer,
            ValidateAudience         = true,
            ValidAudience            = jwtAudience,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey         = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(jwtSecret)),
            ClockSkew                = TimeSpan.FromMinutes(2),
            NameClaimType            = "sub",
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = ctx =>
            {
                var sub = ctx.Principal?.FindFirst("sub")?.Value ?? "?";
                ctx.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("Auth")
                    .LogDebug("[Auth] Token validated for user {UserId}", sub);
                return Task.CompletedTask;
            },
            OnAuthenticationFailed = ctx =>
            {
                ctx.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("Auth")
                    .LogWarning("[Auth] Token validation failed: {Message}", ctx.Exception.Message);
                return Task.CompletedTask;
            }
        };
    });

// Add authorization
builder.Services.AddAuthorization();

// CORS — allow the website in production, everything in development
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        }
        else
        {
            policy.WithOrigins(
                      "https://www.warrancy.com",
                      "https://warrancy.com",
                      "https://api.warrancy.com",
                      "http://localhost:8080"   // local preview
                  )
                  .SetIsOriginAllowedToAllowWildcardSubdomains()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        }
    });
});

var app = builder.Build();

// Migrations are no longer applied on every startup to avoid cold-start delays.
// To apply migrations, set the environment variable APPLY_MIGRATIONS=true
// (e.g. as a one-time App Setting in Azure, or in your CI/CD pipeline).
var applyMigrations = Environment.GetEnvironmentVariable("APPLY_MIGRATIONS");
if (string.Equals(applyMigrations, "true", StringComparison.OrdinalIgnoreCase))
{
    try
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<WarrancyDbContext>();
        Console.WriteLine("[Database] APPLY_MIGRATIONS=true — applying pending migrations...");
        await dbContext.Database.MigrateAsync();
        Console.WriteLine("[Database] Migrations applied successfully.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Database] Error applying migrations: {ex.Message}");
    }
}
else
{
    Console.WriteLine("[Database] Skipping migrations (set APPLY_MIGRATIONS=true to apply).");
}

// Warm up EF model compilation + SQL connection so the first real request is fast.
// This runs the one-time model build and opens a connection to the DB during startup
// instead of penalising the first user request.
try
{
    using var warmupScope = app.Services.CreateScope();
    var warmupDb = warmupScope.ServiceProvider.GetRequiredService<WarrancyDbContext>();
    Console.WriteLine("[Database] Warming up EF model and SQL connection...");
    await warmupDb.Database.ExecuteSqlRawAsync("SELECT 1");
    Console.WriteLine("[Database] Warm-up complete.");
}
catch (Exception ex)
{
    Console.WriteLine($"[Database] Warm-up failed (non-fatal): {ex.Message}");
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(); // Must be before UseAuthentication/UseAuthorization
app.UseHttpsRedirection();
app.UseRequestLogging();
app.UseAuthentication();
app.UseUserSync(); // Auto-sync authenticated users to database
app.UseAuthorization();
app.MapControllers();

Console.WriteLine("[App] Application started successfully");
Console.WriteLine("[Auth] ?? Running with FULL SECURITY - Signature validation enabled");
Console.WriteLine("[Auth] Ready to validate API tokens from Azure AD");
Console.WriteLine("[Database] Using connection: " + (builder.Environment.IsDevelopment() ? "LocalDB" : "Azure SQL"));

app.Run();
