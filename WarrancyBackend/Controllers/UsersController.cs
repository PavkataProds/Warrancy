using System;
using System.Linq;
using System.Threading.Tasks;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using UserModel = WarrancyBackend.User.User;
using WarrancyBackend.Services;
using WarrancyBackend.DTOs;
using WarrancyBackend.Middleware;

namespace WarrancyBackend.Controllers
{
    public class RegisterMeDto
    {
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? Provider { get; set; }
    }
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly IDocumentService _documentService; // Add document service

        public UsersController(IUserService userService, IDocumentService documentService)
        {
            _userService = userService;
            _documentService = documentService;
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetUser(Guid id)
        {
            Debug.WriteLine($"[Backend] GET /api/users/{id}");
            var user = await _userService.GetUserAsync(id);
            if (user == null)
            {
                Debug.WriteLine($"[Backend] User not found: {id}");
                return NotFound();
            }
            Debug.WriteLine($"[Backend] User found: {user.Name} ({user.Email})");
            return Ok(user);
        }

        [HttpGet]
        public async Task<IActionResult> GetAllUsers()
        {
            Debug.WriteLine($"[Backend] GET /api/users");
            var users = await _userService.GetAllUsersAsync();
            Debug.WriteLine($"[Backend] Found {users.Count()} users");
            return Ok(users);
        }

        [HttpGet("me")]
        public async Task<IActionResult> GetCurrentUser()
        {
            try
            {
                var userGuid = HttpContext.GetResolvedUserId();
                
                if (userGuid == null)
                {
                    Debug.WriteLine("[Backend] No user ID found in claims");
                    return Unauthorized("User ID not found in token");
                }

                var user = await _userService.GetUserAsync(userGuid.Value);
                
                if (user == null)
                {
                    Debug.WriteLine($"[Backend] User not found in database: {userGuid}");
                    return NotFound($"User {userGuid} not found in database");
                }

                Debug.WriteLine($"[Backend] Current user: {user.Name} ({user.Email}) [resolved from {userGuid}]");
                return Ok(user);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error getting current user: {ex.Message}");
                return StatusCode(500, "Error retrieving user information");
            }
        }

        /// <summary>
        /// Explicitly registers (or returns) the current authenticated user in the database.
        /// Called by the mobile app after a successful MSAL login, passing the user info
        /// collected from the MSAL ID token (name, email, provider) as a fallback when those
        /// claims are absent or wrong in the access token (common with Apple Sign In).
        /// This is an upsert: safe to call on every login.
        /// </summary>
        [HttpPost("me")]
        public async Task<IActionResult> RegisterCurrentUser([FromBody] RegisterMeDto dto)
        {
            try
            {
                var userGuid = HttpContext.GetResolvedUserId();
                if (userGuid == null)
                    return Unauthorized("User ID not found in token");

                Debug.WriteLine($"[Backend] POST /api/users/me - explicit register for {userGuid}");

                // Check if user already exists (by resolved ID)
                var existing = await _userService.GetUserAsync(userGuid.Value);
                if (existing != null)
                {
                    Debug.WriteLine($"[Backend] User already exists: {existing.Name} ({existing.Email})");

                    bool needsUpdate = false;

                    // Fix placeholder email if we now have the real one from the mobile app
                    if (existing.Email.EndsWith("@warrancy.onmicrosoft.com", StringComparison.OrdinalIgnoreCase)
                        && !string.IsNullOrWhiteSpace(dto.Email)
                        && !dto.Email.EndsWith("@warrancy.onmicrosoft.com", StringComparison.OrdinalIgnoreCase))
                    {
                        existing.Email = dto.Email.Trim();
                        needsUpdate = true;
                        Debug.WriteLine($"[Backend] Fixed placeholder email -> {existing.Email}");
                    }

                    // Fix placeholder name if we now have the real one from the mobile app.
                    // "Unknown User" is assigned by UserSyncMiddleware when the access token
                    // lacks a name claim (common for Entra CIAM custom API scopes).
                    bool isPlaceholderName = existing.Name is "Unknown User" or "User";
                    if (isPlaceholderName
                        && !string.IsNullOrWhiteSpace(dto.Name)
                        && dto.Name != "User"
                        && dto.Name != "Unknown User")
                    {
                        existing.Name = dto.Name.Trim();
                        needsUpdate = true;
                        Debug.WriteLine($"[Backend] Fixed placeholder name -> {existing.Name}");
                    }

                    if (needsUpdate)
                    {
                        existing.UpdatedAt = DateTime.UtcNow;
                        await _userService.UpdateUserAsync(existing);
                    }

                    return Ok(existing);
                }

                // Also check by email to handle cross-provider duplicate accounts
                UserModel? existingByEmail = null;
                if (!string.IsNullOrWhiteSpace(dto.Email)
                    && !dto.Email.EndsWith("@warrancy.onmicrosoft.com", StringComparison.OrdinalIgnoreCase))
                {
                    existingByEmail = await _userService.GetUserByEmailAsync(dto.Email.Trim());
                }

                if (existingByEmail != null)
                {
                    Debug.WriteLine($"[Backend] Found existing user by email: {existingByEmail.Id} ({existingByEmail.Name})");
                    existingByEmail.ExternalProvider = dto.Provider;
                    existingByEmail.UpdatedAt = DateTime.UtcNow;
                    await _userService.UpdateUserAsync(existingByEmail);
                    return Ok(existingByEmail);
                }

                // Create new user — use data from request body (MSAL has richer claims than access token)
                var email = !string.IsNullOrWhiteSpace(dto.Email)
                    ? dto.Email.Trim()
                    : $"{userGuid}@warrancy.onmicrosoft.com";

                var name = !string.IsNullOrWhiteSpace(dto.Name) ? dto.Name.Trim() : "User";

                var newUser = new UserModel
                {
                    Id = userGuid.Value,
                    Name = name,
                    Email = email,
                    ExternalProvider = dto.Provider,
                    ExternalProviderId = userGuid.Value.ToString(),
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                await _userService.AddUserAsync(newUser);
                Debug.WriteLine($"[Backend] Created user via explicit register: {name} ({email}) [{dto.Provider}]");
                return Ok(newUser);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error in RegisterCurrentUser: {ex.Message}");
                Debug.WriteLine($"[Backend] Inner: {ex.InnerException?.Message}");
                return StatusCode(500, new { error = ex.Message, inner = ex.InnerException?.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> AddUser([FromBody] UserModel user)
        {
            try
            {
                Debug.WriteLine($"[Backend] POST /api/users - {user.Email}");
                user.CreatedAt = DateTime.UtcNow;
                user.UpdatedAt = DateTime.UtcNow;
                await _userService.AddUserAsync(user);
                Debug.WriteLine($"[Backend] User created: {user.Name} ({user.Id})");
                return CreatedAtAction(nameof(GetUser), new { id = user.Id }, user);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error creating user: {ex.Message}");
                return StatusCode(500, new { error = "Creation failed", message = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserDto updateDto)
        {
            try
            {
                Debug.WriteLine($"[Backend] PUT /api/users/{id}");
                Debug.WriteLine($"[Backend] Received user update request for Name: {updateDto.Name}");
                
                if (id != updateDto.Id)
                {
                    Debug.WriteLine("[Backend] Error: ID mismatch");
                    return BadRequest("ID in URL doesn't match user ID");
                }

                var existingUser = await _userService.GetUserAsync(id);
                if (existingUser == null)
                {
                    Debug.WriteLine($"[Backend] User not found: {id}");
                    return NotFound();
                }

                // Update only modifiable fields
                if (!string.IsNullOrWhiteSpace(updateDto.Name))
                {
                    Debug.WriteLine($"[Backend] Updating name: {existingUser.Name} -> {updateDto.Name}");
                    existingUser.Name = updateDto.Name.Trim();
                }

                if (updateDto.ProfilePictureUrl != null)
                {
                    Debug.WriteLine($"[Backend] Updating profile picture URL");
                    existingUser.ProfilePictureUrl = updateDto.ProfilePictureUrl;
                }

                if (updateDto.HasSeenTutorial.HasValue)
                {
                    existingUser.HasSeenTutorial = updateDto.HasSeenTutorial.Value;
                    Debug.WriteLine($"[Backend] Updating HasSeenTutorial: {existingUser.HasSeenTutorial}");
                }

                // Preserve immutable fields (these are never changed)
                // - existingUser.Email (managed by identity provider)
                // - existingUser.CreatedAt
                // - existingUser.ExternalProvider
                // - existingUser.ExternalProviderId
                
                existingUser.UpdatedAt = DateTime.UtcNow;

                await _userService.UpdateUserAsync(existingUser);
                
                Debug.WriteLine($"[Backend] User updated successfully: {existingUser.Name} ({existingUser.Id})");
                return NoContent();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error updating user: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Debug.WriteLine($"[Backend] Inner exception: {ex.InnerException.Message}");
                }
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                
                return StatusCode(500, new
                {
                    error = "Update failed",
                    message = ex.Message,
                    innerError = ex.InnerException?.Message
                });
            }
        }

        /// <summary>
        /// Allows fixing the email for the current user when it's still a placeholder
        /// Entra internal email (e.g., {guid}@warrancy.onmicrosoft.com).
        /// This is needed because Google federated users' real emails may not appear
        /// in the access token claims, but the frontend (MSAL ID token) has them.
        /// </summary>
        [HttpPatch("me/email")]
        public async Task<IActionResult> FixMyEmail([FromBody] FixEmailDto dto)
        {
            try
            {
                var userGuid = HttpContext.GetResolvedUserId();

                if (userGuid == null)
                {
                    return Unauthorized("User ID not found in token");
                }

                var existingUser = await _userService.GetUserAsync(userGuid.Value);
                if (existingUser == null)
                {
                    return NotFound("User not found");
                }

                // Only allow fixing if the current email is a placeholder Entra internal email
                if (!existingUser.Email.EndsWith("@warrancy.onmicrosoft.com", StringComparison.OrdinalIgnoreCase))
                {
                    Debug.WriteLine($"[Backend] Email fix rejected - current email is not a placeholder: {existingUser.Email}");
                    return BadRequest("Email can only be fixed when it is a placeholder Entra internal email");
                }

                if (string.IsNullOrWhiteSpace(dto.Email) || !dto.Email.Contains('@') || dto.Email.EndsWith("@warrancy.onmicrosoft.com", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest("A valid external email address is required");
                }

                Debug.WriteLine($"[Backend] Fixing email for user {userGuid}: {existingUser.Email} -> {dto.Email}");
                existingUser.Email = dto.Email.Trim();
                existingUser.UpdatedAt = DateTime.UtcNow;
                await _userService.UpdateUserAsync(existingUser);

                Debug.WriteLine($"[Backend] Email fixed successfully for user {userGuid}");
                return Ok(new { email = existingUser.Email });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error fixing email: {ex.Message}");
                return StatusCode(500, new { error = "Email update failed", message = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(Guid id)
        {
            try
            {
                Debug.WriteLine($"[Backend] DELETE /api/users/{id}");
                
                var user = await _userService.GetUserAsync(id);
                if (user == null)
                {
                    Debug.WriteLine($"[Backend] User not found: {id}");
                    return NotFound(new { error = "User not found" });
                }

                Debug.WriteLine($"[Backend] Deleting user: {user.Name} ({user.Email})");
                
                // Step 1: Delete all document blobs FIRST (before cascade delete)
                Debug.WriteLine($"[Backend] Step 1: Cleaning up all user document blobs...");
                await _documentService.DeleteUserDocumentBlobsAsync(id);
                
                // Step 2: Delete user (cascade deletes documents from database)
                Debug.WriteLine($"[Backend] Step 2: Deleting user (cascade deletes documents)...");
                await _userService.DeleteUserAsync(id);
                
                Debug.WriteLine($"[Backend] ? User {id} deleted successfully (including all blobs)");
                return NoContent();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error deleting user: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Debug.WriteLine($"[Backend] Inner exception: {ex.InnerException.Message}");
                }
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                
                return StatusCode(500, new
                {
                    error = "Deletion failed",
                    message = ex.Message,
                    innerError = ex.InnerException?.Message
                });
            }
        }
    }
}
