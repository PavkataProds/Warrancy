using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarrancyBackend.Data;

namespace WarrancyBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class HealthController : ControllerBase
    {
        private readonly WarrancyDbContext _dbContext;

        public HealthController(WarrancyDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Get()
        {
            try
            {
                // Deep health check: keeps the SQL connection (and Azure SQL Serverless) warm
                await _dbContext.Database.ExecuteSqlRawAsync("SELECT 1");
                return Ok(new { status = "ok", database = "connected" });
            }
            catch (Exception ex)
            {
                return StatusCode(503, new { status = "degraded", database = "unavailable", error = ex.Message });
            }
        }
    }
}
