using System;
using System.Linq;
using System.Threading.Tasks;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using UserModel = WarrancyBackend.User.User;
using WarrancyBackend.Services;

namespace WarrancyBackend.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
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
                var userId = User.FindFirst("oid")?.Value ?? 
                            User.FindFirst("sub")?.Value ??
                            User.FindFirst("http://schemas.microsoft.com/identity/claims/objectidentifier")?.Value;
                
                if (string.IsNullOrEmpty(userId))
                {
                    Debug.WriteLine("[Backend] No user ID found in claims");
                    return Unauthorized("User ID not found in token");
                }

                if (!Guid.TryParse(userId, out var userGuid))
                {
                    Debug.WriteLine($"[Backend] Invalid user ID format: {userId}");
                    return BadRequest("Invalid user ID format");
                }

                var user = await _userService.GetUserAsync(userGuid);
                
                if (user == null)
                {
                    Debug.WriteLine($"[Backend] User not found in database: {userGuid}");
                    return NotFound($"User {userGuid} not found in database");
                }

                Debug.WriteLine($"[Backend] Current user: {user.Name} ({user.Email})");
                return Ok(user);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error getting current user: {ex.Message}");
                return StatusCode(500, "Error retrieving user information");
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
        public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UserModel user)
        {
            try
            {
                Debug.WriteLine($"[Backend] PUT /api/users/{id}");
                Debug.WriteLine($"[Backend] Received user update: Name={user.Name}, Email={user.Email}");
                
                if (id != user.Id)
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

                // Email is managed by Microsoft Entra - cannot be changed
                if (existingUser.Email != user.Email)
                {
                    Debug.WriteLine($"[Backend] Rejected email change attempt: {existingUser.Email} -> {user.Email}");
                    return BadRequest(new
                    {
                        error = "Email cannot be modified",
                        message = "Email is managed by your identity provider (Microsoft Entra)"
                    });
                }

                // Preserve immutable fields
                user.CreatedAt = existingUser.CreatedAt;
                user.Email = existingUser.Email; // Ensure email doesn't change
                user.ExternalProvider = existingUser.ExternalProvider;
                user.ExternalProviderId = existingUser.ExternalProviderId;
                
                // Update modifiable fields
                user.Name = user.Name?.Trim() ?? existingUser.Name;
                user.ProfilePictureUrl = user.ProfilePictureUrl ?? existingUser.ProfilePictureUrl;
                user.UpdatedAt = DateTime.UtcNow;

                await _userService.UpdateUserAsync(user);
                
                Debug.WriteLine($"[Backend] User updated successfully: {user.Name} ({user.Id})");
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
                
                // This will cascade delete all documents if configured properly
                await _userService.DeleteUserAsync(id);
                
                Debug.WriteLine($"[Backend] User {id} deleted successfully (including all documents via cascade)");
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
