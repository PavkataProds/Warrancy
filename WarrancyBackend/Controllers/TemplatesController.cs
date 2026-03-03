using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WarrancyBackend.Document.Template;
using WarrancyBackend.Services;
using System;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Linq;

namespace WarrancyBackend.Controllers
{
    /// <summary>
    /// API controller for managing document templates
    /// </summary>
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class TemplatesController : ControllerBase
    {
        private readonly TemplateService _templateService;

        public TemplatesController(TemplateService templateService)
        {
            _templateService = templateService;
        }

        /// <summary>
        /// Get all templates for the authenticated user
        /// </summary>
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserTemplates(Guid userId)
        {
            Debug.WriteLine($"[Backend] GET /api/templates/user/{userId}");
            
            var templates = await _templateService.GetUserTemplatesAsync(userId);
            var templateList = templates.ToList();
            
            Debug.WriteLine($"[Backend] Found {templateList.Count} templates for user: {userId}");
            return Ok(templateList);
        }

        /// <summary>
        /// Get all shared/public templates
        /// </summary>
        [HttpGet("shared")]
        public async Task<IActionResult> GetSharedTemplates()
        {
            Debug.WriteLine($"[Backend] GET /api/templates/shared");
            
            var templates = await _templateService.GetSharedTemplatesAsync();
            var templateList = templates.ToList();
            
            Debug.WriteLine($"[Backend] Found {templateList.Count} shared templates");
            return Ok(templateList);
        }

        /// <summary>
        /// Get a specific template by ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetTemplate(Guid id, [FromQuery] Guid userId)
        {
            Debug.WriteLine($"[Backend] GET /api/templates/{id} for user {userId}");
            
            var template = await _templateService.GetTemplateAsync(id, userId);
            
            if (template == null)
            {
                Debug.WriteLine($"[Backend] Template not found or access denied: {id}");
                return NotFound(new { message = "Template not found or access denied" });
            }
            
            Debug.WriteLine($"[Backend] Template found: {template.Id}, Name: {template.Name}");
            return Ok(template);
        }

        /// <summary>
        /// Create a new template
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateTemplate([FromBody] DocumentTemplate template, [FromQuery] Guid userId)
        {
            Debug.WriteLine($"[Backend] POST /api/templates for user {userId}");
            Debug.WriteLine($"[Backend] Template name: {template.Name}, Fields: {template.Fields.Count}");
            
            var (success, error, createdTemplate) = await _templateService.CreateTemplateAsync(template, userId);
            
            if (!success)
            {
                Debug.WriteLine($"[Backend] Template creation failed: {error}");
                return BadRequest(new { message = error });
            }
            
            Debug.WriteLine($"[Backend] Template created successfully: {createdTemplate!.Id}");
            return CreatedAtAction(
                nameof(GetTemplate), 
                new { id = createdTemplate.Id, userId = userId }, 
                createdTemplate);
        }

        /// <summary>
        /// Update an existing template
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTemplate(Guid id, [FromBody] DocumentTemplate template, [FromQuery] Guid userId)
        {
            Debug.WriteLine($"[Backend] PUT /api/templates/{id} for user {userId}");
            
            // Ensure the ID in the URL matches the template ID
            if (id != template.Id)
            {
                Debug.WriteLine($"[Backend] Template ID mismatch: URL {id} vs Body {template.Id}");
                return BadRequest(new { message = "Template ID mismatch" });
            }
            
            var (success, error) = await _templateService.UpdateTemplateAsync(template, userId);
            
            if (!success)
            {
                Debug.WriteLine($"[Backend] Template update failed: {error}");
                
                if (error?.Contains("Unauthorized") == true)
                {
                    return Forbid();
                }
                
                return BadRequest(new { message = error });
            }
            
            Debug.WriteLine($"[Backend] Template updated successfully: {id}");
            return NoContent();
        }

        /// <summary>
        /// Delete a template
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTemplate(Guid id, [FromQuery] Guid userId)
        {
            Debug.WriteLine($"[Backend] DELETE /api/templates/{id} for user {userId}");
            
            var (success, error) = await _templateService.DeleteTemplateAsync(id, userId);
            
            if (!success)
            {
                Debug.WriteLine($"[Backend] Template deletion failed: {error}");
                
                if (error?.Contains("Unauthorized") == true)
                {
                    return Forbid();
                }
                
                if (error?.Contains("not found") == true)
                {
                    return NotFound(new { message = error });
                }
                
                return BadRequest(new { message = error });
            }
            
            Debug.WriteLine($"[Backend] Template deleted successfully: {id}");
            return NoContent();
        }

        /// <summary>
        /// Duplicate a template
        /// </summary>
        [HttpPost("{id}/duplicate")]
        public async Task<IActionResult> DuplicateTemplate(Guid id, [FromQuery] Guid userId)
        {
            Debug.WriteLine($"[Backend] POST /api/templates/{id}/duplicate for user {userId}");
            
            var (success, error, duplicatedTemplate) = await _templateService.DuplicateTemplateAsync(id, userId);
            
            if (!success)
            {
                Debug.WriteLine($"[Backend] Template duplication failed: {error}");
                
                if (error?.Contains("not found") == true || error?.Contains("access denied") == true)
                {
                    return NotFound(new { message = error });
                }
                
                return BadRequest(new { message = error });
            }
            
            Debug.WriteLine($"[Backend] Template duplicated successfully: {duplicatedTemplate!.Id}");
            return CreatedAtAction(
                nameof(GetTemplate), 
                new { id = duplicatedTemplate.Id, userId = userId }, 
                duplicatedTemplate);
        }
    }
}
