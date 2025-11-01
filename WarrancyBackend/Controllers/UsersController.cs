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
            var user = await _userService.GetUserAsync(id);
            if (user == null) return NotFound();
            return Ok(user);
        }

        [HttpGet]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await _userService.GetAllUsersAsync();
            return Ok(users);
        }

        [HttpGet("me")]
        public async Task<IActionResult> GetCurrentUser()
        {
            try
            {
                var userId = User.FindFirst("oid")?.Value ?? User.FindFirst("sub")?.Value;
                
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
            await _userService.AddUserAsync(user);
            return CreatedAtAction(nameof(GetUser), new { id = user.Id }, user);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UserModel user)
        {
            if (id != user.Id) return BadRequest();
            await _userService.UpdateUserAsync(user);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(Guid id)
        {
            await _userService.DeleteUserAsync(id);
            return NoContent();
        }
    }
}
