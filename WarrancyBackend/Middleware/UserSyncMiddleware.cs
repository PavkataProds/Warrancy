using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using WarrancyBackend.Data;
using UserModel = WarrancyBackend.User.User;

namespace WarrancyBackend.Middleware
{
    /// <summary>
    /// Middleware to automatically sync authenticated users to the database
    /// Ensures the user exists before processing any requests
    /// </summary>
    public class UserSyncMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<UserSyncMiddleware> _logger;

        public UserSyncMiddleware(RequestDelegate next, ILogger<UserSyncMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context, WarrancyDbContext dbContext)
        {
            // Log that middleware is running
            _logger.LogDebug($"[UserSync] Middleware invoked for {context.Request.Method} {context.Request.Path}");
            
            // Only process authenticated requests
            if (context.User.Identity?.IsAuthenticated == true)
            {
                _logger.LogInformation($"[UserSync] Processing authenticated user");
                
                // DEBUG: Log ALL claims to see what's available
                var allClaims = context.User.Claims.Select(c => $"{c.Type}={c.Value}").ToList();
                _logger.LogInformation($"[UserSync] Available claims: {string.Join(", ", allClaims)}");
                
                try
                {
                    var userId = context.User.FindFirst("oid")?.Value ?? 
                                 context.User.FindFirst("sub")?.Value ??
                                 context.User.FindFirst("http://schemas.microsoft.com/identity/claims/objectidentifier")?.Value;
                    
                    _logger.LogInformation($"[UserSync] User ID from claims: {userId ?? "NULL"}");
                    
                    if (!string.IsNullOrEmpty(userId) && Guid.TryParse(userId, out var userGuid))
                    {
                        _logger.LogInformation($"[UserSync] Checking if user exists: {userGuid}");
                        
                        // Check if user exists
                        var existingUser = await dbContext.Users.FindAsync(userGuid);
                        
                        // Extract email from claims - try multiple claim types
                        // For Google federated users, preferred_username is often the Entra internal UPN,
                        // so we must check dedicated email claims first and skip internal Entra emails.
                        var email = context.User.FindFirst("email")?.Value
                                    ?? context.User.FindFirst("emails")?.Value
                                    ?? context.User.FindFirst(ClaimTypes.Email)?.Value
                                    ?? context.User.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress")?.Value
                                    ?? context.User.FindFirst("signInNames.emailAddress")?.Value;
                        
                        // Only use preferred_username if it's a real external email (not the Entra internal UPN)
                        if (string.IsNullOrEmpty(email))
                        {
                            var preferredUsername = context.User.FindFirst("preferred_username")?.Value;
                            if (!string.IsNullOrEmpty(preferredUsername) && 
                                !preferredUsername.EndsWith("@warrancy.onmicrosoft.com", StringComparison.OrdinalIgnoreCase))
                            {
                                email = preferredUsername;
                            }
                        }
                        
                        // Last resort: search all claims for anything that looks like a real email
                        if (string.IsNullOrEmpty(email))
                        {
                            var emailClaim = context.User.Claims
                                .FirstOrDefault(c => !string.IsNullOrEmpty(c.Value) &&
                                                     c.Value.Contains('@') &&
                                                     !c.Value.EndsWith("@warrancy.onmicrosoft.com", StringComparison.OrdinalIgnoreCase) &&
                                                     c.Value.Contains('.'));
                            if (emailClaim != null)
                            {
                                email = emailClaim.Value;
                                _logger.LogInformation($"[UserSync] Found real email in claim '{emailClaim.Type}': {email}");
                            }
                        }
                        
                        // Final fallback to the internal Entra email
                        if (string.IsNullOrEmpty(email))
                        {
                            email = context.User.FindFirst("preferred_username")?.Value
                                    ?? $"{userGuid}@warrancy.onmicrosoft.com";
                            _logger.LogWarning($"[UserSync] Could not find real email, using fallback: {email}");
                        }

                        if (existingUser == null)
                        {
                            _logger.LogInformation($"[UserSync] User not found, creating new user");
                            
                            // Create new user from claims
                            var name = context.User.FindFirst("name")?.Value ?? 
                                      context.User.FindFirst(ClaimTypes.Name)?.Value ?? 
                                      "Unknown User";
                            
                            var provider = context.User.FindFirst("idp")?.Value ?? 
                                          context.User.FindFirst("http://schemas.microsoft.com/identity/claims/identityprovider")?.Value;
                            
                            var profilePicture = context.User.FindFirst("picture")?.Value;

                            var newUser = new UserModel
                            {
                                Id = userGuid,
                                Name = name,
                                Email = email,
                                ExternalProvider = provider,
                                ExternalProviderId = userId,
                                ProfilePictureUrl = profilePicture
                            };

                            dbContext.Users.Add(newUser);
                            await dbContext.SaveChangesAsync();
                            
                            _logger.LogInformation($"[UserSync] Created new user: {name} ({email}) - ID: {userGuid}");
                        }
                        else
                        {
                            _logger.LogDebug($"[UserSync] User exists: {existingUser.Name} - ID: {userGuid}");
                            
                            // Fix placeholder email: if the stored email is an Entra internal UPN
                            // and we now have a real email from claims, update it
                            if (existingUser.Email.EndsWith("@warrancy.onmicrosoft.com", StringComparison.OrdinalIgnoreCase) &&
                                !email.EndsWith("@warrancy.onmicrosoft.com", StringComparison.OrdinalIgnoreCase))
                            {
                                _logger.LogInformation($"[UserSync] Fixing placeholder email: {existingUser.Email} -> {email}");
                                existingUser.Email = email;
                                existingUser.UpdatedAt = DateTime.UtcNow;
                                await dbContext.SaveChangesAsync();
                            }
                        }
                    }
                    else
                    {
                        _logger.LogWarning($"[UserSync] ?? Could not extract valid user ID from claims");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[UserSync] ? Error syncing user to database");
                    // Don't block the request if user sync fails
                }
            }
            else
            {
                _logger.LogDebug($"[UserSync] ?? Request is not authenticated, skipping user sync");
            }

            await _next(context);
        }
    }

    /// <summary>
    /// Extension method to register the middleware
    /// </summary>
    public static class UserSyncMiddlewareExtensions
    {
        public static IApplicationBuilder UseUserSync(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<UserSyncMiddleware>();
        }
    }
}
