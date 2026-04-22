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

// CONFIGURE AUTHENTICATION FOR YOUR API WITH FULL SECURITY
var clientId = builder.Configuration["AzureAdB2C:ClientId"];
var tenantId = builder.Configuration["AzureAdB2C:TenantGuid"]
    ?? throw new InvalidOperationException("AzureAdB2C:TenantGuid is not configured.");

// CIAM (External ID) configuration
var ciamDomain = "warrancy.ciamlogin.com";
var ciamTenantDomain = "warrancy.onmicrosoft.com";

Console.WriteLine($"[Auth] Configuring authentication for API");
Console.WriteLine($"[Auth] Tenant ID: {tenantId}");
Console.WriteLine($"[Auth] Client ID: {clientId}");
Console.WriteLine($"[Auth] CIAM Domain: {ciamDomain}");

// JWT secret for backend-issued tokens
var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Jwt:Secret is not configured.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "warrancy-backend";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "warrancy-app";

builder.Services.AddAuthentication(options =>
    {
        // Use a policy scheme that dynamically selects the right JWT handler
        options.DefaultAuthenticateScheme = "Smart";
        options.DefaultChallengeScheme = "Smart";
    })
    .AddPolicyScheme("Smart", "CIAM or Backend JWT", options =>
    {
        // Inspect the token and forward to the correct handler
        options.ForwardDefaultSelector = context =>
        {
            var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
            if (authHeader != null && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                var token = authHeader["Bearer ".Length..].Trim();
                // Backend tokens are HMAC-SHA256 signed JWTs — peek at the payload
                try
                {
                    var parts = token.Split('.');
                    if (parts.Length == 3)
                    {
                        var payload = System.Text.Encoding.UTF8.GetString(
                            Convert.FromBase64String(parts[1]
                                .Replace('-', '+').Replace('_', '/')
                                .PadRight(parts[1].Length + (4 - parts[1].Length % 4) % 4, '=')));
                        if (payload.Contains("\"token_source\":\"warrancy_backend\""))
                            return "Backend";
                    }
                }
                catch { /* fall through to CIAM */ }
            }
            return JwtBearerDefaults.AuthenticationScheme;
        };
    })
    .AddJwtBearer("Backend", options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(jwtSecret)),
            ClockSkew = TimeSpan.FromMinutes(2),
            NameClaimType = "sub",
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = ctx =>
            {
                var sub = ctx.Principal?.FindFirst("sub")?.Value ?? "?";
                Console.WriteLine($"[Auth] ✅ Backend token validated for user {sub}");
                return Task.CompletedTask;
            },
            OnAuthenticationFailed = ctx =>
            {
                Console.WriteLine($"[Auth] ❌ Backend token failed: {ctx.Exception.Message}");
                return Task.CompletedTask;
            }
        };
    })
    .AddJwtBearer(options =>
    {
        // Disable ASP.NET Core's default inbound claim type mapping.
        // By default, standard JWT claims like "sub", "email", "name" are renamed to
        // long XML URIs (e.g. "sub" → ClaimTypes.NameIdentifier). This breaks
        // middleware code that looks for claims by their original JWT names — critically,
        // Apple federated users whose access tokens may only have "sub" (no "oid").
        options.MapInboundClaims = false;
        
        // CIAM Authority - use tenant ID format, not user flow
        options.Authority = $"https://{ciamDomain}/{tenantId}/v2.0";
        
        // Explicitly set the metadata address for CIAM
        options.MetadataAddress = $"https://{ciamDomain}/{tenantId}/v2.0/.well-known/openid-configuration";
        
        Console.WriteLine($"[Auth] Authority: {options.Authority}");
        Console.WriteLine($"[Auth] Metadata Address: {options.MetadataAddress}");
        
        // Token validation parameters with FULL SECURITY
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = new[]
            {
                $"https://{ciamDomain}/{tenantId}/v2.0",  // CIAM issuer
                $"https://sts.windows.net/{tenantId}/",  // Standard Azure AD v1.0
                $"https://login.microsoftonline.com/{tenantId}/v2.0"  // Standard Azure AD v2.0
            },
            ValidateAudience = true,
            ValidAudiences = new[] 
            { 
                clientId,                      // Your client ID
                $"api://{clientId}",          // Your API scope (primary)
                $"api://{clientId}/access",   // Your API scope with path
                "00000003-0000-0000-c000-000000000000"  // Microsoft Graph (for backward compatibility)
            },
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,  // ? FULL SIGNATURE VALIDATION ENABLED
            RequireSignedTokens = true,       // ? REQUIRE SIGNED TOKENS
            ClockSkew = TimeSpan.FromMinutes(5),
            NameClaimType = "name",
            RoleClaimType = "roles"
        };

        // Metadata refresh configuration
        options.RefreshInterval = TimeSpan.FromMinutes(30);
        options.SaveToken = true;  // Save token for debugging
        
        Console.WriteLine($"[Auth] ? Full security enabled: Signature validation ON, Signed tokens required");
        Console.WriteLine($"[Auth] Configured to download CIAM signing keys");

        // Event handlers for debugging
        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                Console.WriteLine($"[Auth] ? Authentication failed: {context.Exception.Message}");
                Console.WriteLine($"[Auth] Exception Type: {context.Exception.GetType().Name}");
                
                if (context.Exception is SecurityTokenInvalidSignatureException)
                {
                    Console.WriteLine($"[Auth] Signature validation error - key mismatch");
                }
                else if (context.Exception is SecurityTokenInvalidAudienceException audEx)
                {
                    Console.WriteLine($"[Auth] Invalid audience error");
                }
                else if (context.Exception is SecurityTokenInvalidIssuerException issEx)
                {
                    Console.WriteLine($"[Auth] Invalid issuer error");
                    var issuerMatch = System.Text.RegularExpressions.Regex.Match(
                        issEx.Message, @"Issuer: '([^']+)'");
                    if (issuerMatch.Success)
                    {
                        Console.WriteLine($"[Auth] Token issuer was: {issuerMatch.Groups[1].Value}");
                    }
                }
                else if (context.Exception is SecurityTokenSignatureKeyNotFoundException keyEx)
                {
                    Console.WriteLine($"[Auth] Signing key not found");
                    var kidMatch = System.Text.RegularExpressions.Regex.Match(
                        keyEx.Message, @"kid is: '([^']+)'");
                    if (kidMatch.Success)
                    {
                        Console.WriteLine($"[Auth] Token's kid: {kidMatch.Groups[1].Value}");
                    }
                }
                else if (context.Exception.Message.Contains("No security keys"))
                {
                    Console.WriteLine($"[Auth] ?? CRITICAL: No signing keys downloaded!");
                    Console.WriteLine($"[Auth] Check metadata endpoint: {context.Options.MetadataAddress}");
                }
                
                if (context.Exception.InnerException != null)
                {
                    Console.WriteLine($"[Auth] Inner exception: {context.Exception.InnerException.Message}");
                }
                return Task.CompletedTask;
            },
            OnTokenValidated = context =>
            {
                var claims = context.Principal?.Claims;
                var name = claims?.FirstOrDefault(c => c.Type == "name")?.Value ?? "Unknown";
                var email = claims?.FirstOrDefault(c => c.Type == "email" || c.Type == "unique_name" || c.Type == "preferred_username")?.Value ?? "Unknown";
                var issuer = claims?.FirstOrDefault(c => c.Type == "iss")?.Value ?? "Unknown";
                var audience = claims?.FirstOrDefault(c => c.Type == "aud")?.Value ?? "Unknown";
                var appId = claims?.FirstOrDefault(c => c.Type == "appid" || c.Type == "azp")?.Value ?? "Unknown";
                var sub = claims?.FirstOrDefault(c => c.Type == "sub")?.Value ?? "Unknown";
                
                Console.WriteLine($"[Auth] ? Token validated successfully!");
                Console.WriteLine($"[Auth] User: {name} ({email})");
                Console.WriteLine($"[Auth] Subject (sub): {sub}");
                Console.WriteLine($"[Auth] Issuer: {issuer}");
                Console.WriteLine($"[Auth] Audience: {audience}");
                Console.WriteLine($"[Auth] App ID: {appId}");
                
                return Task.CompletedTask;
            },
            OnChallenge = context =>
            {
                Console.WriteLine($"[Auth] ?? Challenge: Error='{context.Error}', Description='{context.ErrorDescription}'");
                return Task.CompletedTask;
            },
            OnMessageReceived = context =>
            {
                var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
                Console.WriteLine($"[Auth] OnMessageReceived - Has Authorization header: {authHeader != null}");
                
                if (authHeader != null)
                {
                    var parts = authHeader.Split(' ');
                    if (parts.Length == 2 && parts[0] == "Bearer")
                    {
                        var token = parts[1];
                        Console.WriteLine($"[Auth] ?? Received Bearer token (length: {token.Length})");
                        
                        // Decode token header
                        try
                        {
                            var tokenParts = token.Split('.');
                            if (tokenParts.Length >= 2)
                            {
                                var headerJson = System.Text.Encoding.UTF8.GetString(
                                    Convert.FromBase64String(tokenParts[0]
                                        .Replace('-', '+')
                                        .Replace('_', '/')
                                        .PadRight(tokenParts[0].Length + (4 - tokenParts[0].Length % 4) % 4, '=')));
                                Console.WriteLine($"[Auth] Token Header: {headerJson}");
                                
                                // Also decode payload for issuer/audience debugging
                                var payloadJson = System.Text.Encoding.UTF8.GetString(
                                    Convert.FromBase64String(tokenParts[1]
                                        .Replace('-', '+')
                                        .Replace('_', '/')
                                        .PadRight(tokenParts[1].Length + (4 - tokenParts[1].Length % 4) % 4, '=')));
                                
                                // Extract just iss and aud for debugging
                                var issMatch = System.Text.RegularExpressions.Regex.Match(payloadJson, @"""iss""\s*:\s*""([^""]+)""");
                                var audMatch = System.Text.RegularExpressions.Regex.Match(payloadJson, @"""aud""\s*:\s*""([^""]+)""");
                                
                                if (issMatch.Success)
                                    Console.WriteLine($"[Auth] Token Issuer (iss): {issMatch.Groups[1].Value}");
                                if (audMatch.Success)
                                    Console.WriteLine($"[Auth] Token Audience (aud): {audMatch.Groups[1].Value}");
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"[Auth] Could not decode token: {ex.Message}");
                        }
                    }
                    else
                    {
                        Console.WriteLine($"[Auth] ?? Authorization header format invalid: '{authHeader}'");
                    }
                }
                else
                {
                    Console.WriteLine($"[Auth] ?? No Authorization header present");
                }
                return Task.CompletedTask;
            }
        };
        
        if (builder.Environment.IsDevelopment())
        {
            options.RequireHttpsMetadata = false;
        }
    });

// Add authorization
builder.Services.AddAuthorization();

// Add CORS for development
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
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
    app.UseCors();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseUserSync(); // Auto-sync authenticated users to database
app.UseAuthorization();
app.MapControllers();

Console.WriteLine("[App] Application started successfully");
Console.WriteLine("[Auth] ?? Running with FULL SECURITY - Signature validation enabled");
Console.WriteLine("[Auth] Ready to validate API tokens from Azure AD");
Console.WriteLine("[Database] Using connection: " + (builder.Environment.IsDevelopment() ? "LocalDB" : "Azure SQL"));

app.Run();
