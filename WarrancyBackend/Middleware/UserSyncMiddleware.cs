using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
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

        /// <summary>
        /// Produces a stable GUID from an arbitrary string (e.g. Apple's non-GUID subject).
        /// Uses MD5 purely for deterministic mapping — not for cryptographic security.
        /// </summary>
        private static Guid DeterministicGuid(string input)
        {
            var hash = MD5.HashData(Encoding.UTF8.GetBytes(input));
            return new Guid(hash);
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
                
                // Backend-issued tokens: sub is already the user's DB GUID.
                // No upsert needed — user was already created during their initial Entra login.
                var tokenSource = context.User.FindFirst("token_source")?.Value;
                if (tokenSource == "warrancy_backend")
                {
                    var sub = context.User.FindFirst("sub")?.Value;
                    if (!string.IsNullOrEmpty(sub) && Guid.TryParse(sub, out var backendUserId))
                    {
                        _logger.LogInformation("[UserSync] Backend token — user {UserId}", backendUserId);
                    }
                    else
                    {
                        _logger.LogWarning("[UserSync] Backend token missing valid sub claim");
                    }
                    await _next(context);
                    return;
                }
                
                try
                {
                    var oidValue = context.User.FindFirst("oid")?.Value ??
                                   context.User.FindFirst("http://schemas.microsoft.com/identity/claims/objectidentifier")?.Value;
                    var subValue = context.User.FindFirst("sub")?.Value
                                   // Safety net: if MapInboundClaims is ever re-enabled, ASP.NET
                                   // renames "sub" to ClaimTypes.NameIdentifier.
                                   ?? context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                    
                    // Prefer oid (always a GUID in Entra), fall back to sub.
                    // Apple federated users may have no oid in the access token; their sub is
                    // Apple's non-GUID subject identifier (e.g. "000108.abc123..."). In that
                    // case we generate a deterministic GUID so the DB primary key is stable.
                    string userId;
                    Guid userGuid;
                    
                    if (!string.IsNullOrEmpty(oidValue) && Guid.TryParse(oidValue, out var parsedOid))
                    {
                        userId = oidValue;
                        userGuid = parsedOid;
                        _logger.LogInformation($"[UserSync] Resolved user by oid: {userGuid}");
                    }
                    else if (!string.IsNullOrEmpty(subValue))
                    {
                        userId = subValue;
                        // sub may be a GUID (some providers) or a plain string (Apple).
                        if (!Guid.TryParse(subValue, out userGuid))
                        {
                            // Deterministic GUID from the sub string so the same identity
                            // always maps to the same DB primary key across requests.
                            userGuid = DeterministicGuid(subValue);
                            _logger.LogInformation($"[UserSync] Non-GUID sub '{subValue}' -> deterministic GUID {userGuid}");
                        }
                        else
                        {
                            _logger.LogInformation($"[UserSync] Resolved user by sub GUID: {userGuid}");
                        }
                    }
                    else
                    {
                        _logger.LogWarning($"[UserSync] No oid or sub claim found — skipping sync");
                        await _next(context);
                        return;
                    }
                    
                    // Resolve display name from claims once — used in both the create-new and
                    // fix-existing branches below.
                    // Entra External ID (CIAM) access tokens for custom API scopes may not
                    // include a "name" claim; fall back to given_name + family_name.
                    var resolvedGivenName  = context.User.FindFirst("given_name")?.Value;
                    var resolvedFamilyName = context.User.FindFirst("family_name")?.Value;
                    var resolvedNameFromParts = (resolvedGivenName, resolvedFamilyName) switch
                    {
                        ({ Length: > 0 }, { Length: > 0 }) => $"{resolvedGivenName} {resolvedFamilyName}",
                        ({ Length: > 0 }, _)               => resolvedGivenName,
                        (_, { Length: > 0 })               => resolvedFamilyName,
                        _                                  => null
                    };
                    var resolvedName =
                        context.User.FindFirst("name")?.Value ??
                        context.User.FindFirst(ClaimTypes.Name)?.Value ??
                        resolvedNameFromParts ??
                        "Unknown User";

                    // Check if user exists
                    var existingUser = await dbContext.Users.FindAsync(userGuid);
                    
                    // Also check by ExternalProviderId for providers (like Apple) that use
                    // a non-GUID sub which we converted to a deterministic GUID above.
                    if (existingUser == null && !string.IsNullOrEmpty(subValue) && subValue != userId)
                    {
                        existingUser = await dbContext.Users.FirstOrDefaultAsync(u => u.ExternalProviderId == subValue);
                        if (existingUser != null)
                        {
                            _logger.LogInformation($"[UserSync] Found user by ExternalProviderId: {existingUser.Id}");
                        }
                    }
                    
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
                        // Check if a user with the same email already exists (e.g. signed in
                        // with Google first, now signing in with Apple using the same email).
                        // Entra assigns different oids per identity provider, so the same
                        // person can have two oid values pointing to the same email.
                        var existingByEmail = !string.IsNullOrEmpty(email) 
                            ? await dbContext.Users.FirstOrDefaultAsync(u => u.Email == email)
                            : null;

                        if (existingByEmail != null)
                        {
                            _logger.LogInformation($"[UserSync] User with email '{email}' already exists (ID: {existingByEmail.Id}), " +
                                $"current oid: {userGuid}");
                            
                            // Update the provider info to reflect the current sign-in method.
                            var provider = context.User.FindFirst("idp")?.Value ?? 
                                          context.User.FindFirst("http://schemas.microsoft.com/identity/claims/identityprovider")?.Value;
                            
                            existingByEmail.ExternalProvider = provider;
                            existingByEmail.ExternalProviderId = userId;
                            existingByEmail.UpdatedAt = DateTime.UtcNow;
                            await dbContext.SaveChangesAsync();
                            
                            // Store the REAL database user ID so controllers can find this user
                            // even though the JWT oid/sub differs from the original DB primary key.
                            context.Items["ResolvedUserId"] = existingByEmail.Id;
                            
                            _logger.LogInformation($"[UserSync] Mapped {userGuid} -> DB user {existingByEmail.Id} ({existingByEmail.Name})");
                        }
                        else
                        {
                            _logger.LogInformation($"[UserSync] User not found, creating new user");
                        
                            // Create new user from claims (name already resolved above).
                            var provider = context.User.FindFirst("idp")?.Value ?? 
                                          context.User.FindFirst("http://schemas.microsoft.com/identity/claims/identityprovider")?.Value;
                        
                            var profilePicture = context.User.FindFirst("picture")?.Value;

                            var newUser = new UserModel
                            {
                                Id = userGuid,
                                Name = resolvedName,
                                Email = email,
                                ExternalProvider = provider,
                                ExternalProviderId = userId,
                                ProfilePictureUrl = profilePicture
                            };

                            dbContext.Users.Add(newUser);
                            await dbContext.SaveChangesAsync();
                        
                            _logger.LogInformation($"[UserSync] Created new user: {resolvedName} ({email}) - ID: {userGuid}");
                            
                            // Store the DB user ID
                            context.Items["ResolvedUserId"] = userGuid;
                        }
                    }
                    else
                    {
                        _logger.LogDebug($"[UserSync] User exists: {existingUser.Name} - ID: {existingUser.Id}");
                        
                        // Store the DB user ID (use existingUser.Id which is the real DB key)
                        context.Items["ResolvedUserId"] = existingUser.Id;
                        
                        // Fix placeholder email: if the stored email is an Entra internal UPN
                        // and we now have a real email from claims, update it
                        bool middlewareNeedsUpdate = false;

                        if (existingUser.Email.EndsWith("@warrancy.onmicrosoft.com", StringComparison.OrdinalIgnoreCase) &&
                            !string.IsNullOrEmpty(email) &&
                            !email.EndsWith("@warrancy.onmicrosoft.com", StringComparison.OrdinalIgnoreCase))
                        {
                            _logger.LogInformation($"[UserSync] Fixing placeholder email: {existingUser.Email} -> {email}");
                            existingUser.Email = email;
                            middlewareNeedsUpdate = true;
                        }

                        // Fix placeholder name: "Unknown User" is written when the access token
                        // lacks a name claim. If we now see a real name in claims, update it.
                        bool isPlaceholderName = existingUser.Name is "Unknown User" or "User";
                        if (isPlaceholderName && resolvedName != "Unknown User" && resolvedName != "User")
                        {
                            _logger.LogInformation($"[UserSync] Fixing placeholder name: {existingUser.Name} -> {resolvedName}");
                            existingUser.Name = resolvedName;
                            middlewareNeedsUpdate = true;
                        }

                        if (middlewareNeedsUpdate)
                        {
                            existingUser.UpdatedAt = DateTime.UtcNow;
                            await dbContext.SaveChangesAsync();
                        }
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

        /// <summary>
        /// Gets the resolved database user ID for the current request.
        /// The UserSyncMiddleware sets this after resolving the user (handles the case
        /// where different identity providers produce different oids for the same user).
        /// Falls back to parsing the oid/sub claim if the middleware didn't set it.
        /// </summary>
        public static Guid? GetResolvedUserId(this HttpContext context)
        {
            // First check if middleware resolved the ID (handles cross-provider accounts)
            if (context.Items.TryGetValue("ResolvedUserId", out var resolved) && resolved is Guid resolvedGuid)
            {
                return resolvedGuid;
            }

            // Fallback: parse from JWT claims directly (same logic as the middleware)
            var oidValue = context.User.FindFirst("oid")?.Value ??
                           context.User.FindFirst("http://schemas.microsoft.com/identity/claims/objectidentifier")?.Value;
            if (!string.IsNullOrEmpty(oidValue) && Guid.TryParse(oidValue, out var oidGuid))
                return oidGuid;

            var subValue = context.User.FindFirst("sub")?.Value
                           ?? context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(subValue))
            {
                if (Guid.TryParse(subValue, out var subGuid))
                    return subGuid;
                // Non-GUID sub (e.g. Apple) — return deterministic GUID
                return MD5Guid(subValue);
            }

            return null;
        }

        private static Guid MD5Guid(string input)
        {
            var hash = MD5.HashData(Encoding.UTF8.GetBytes(input));
            return new Guid(hash);
        }
    }
}
