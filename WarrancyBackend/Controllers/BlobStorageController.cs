using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarrancyBackend.Services;

namespace WarrancyBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class BlobStorageController : ControllerBase
    {
        private readonly IBlobStorageService _blobStorageService;
        private readonly ILogger<BlobStorageController> _logger;

        // Allowed file types
        private static readonly string[] AllowedImageTypes = { "image/jpeg", "image/jpg", "image/png", "image/gif", "image/webp" };
        private static readonly string[] AllowedDocumentTypes = { "application/pdf", "application/msword", "application/vnd.openxmlformats-officedocument.wordprocessingml.document" };
        
        // Max file size: 10MB
        private const long MaxFileSize = 10 * 1024 * 1024;

        public BlobStorageController(IBlobStorageService blobStorageService, ILogger<BlobStorageController> logger)
        {
            _blobStorageService = blobStorageService;
            _logger = logger;
        }

        /// <summary>
        /// Upload an image file
        /// </summary>
        [HttpPost("upload-image")]
        [ProducesResponseType(typeof(UploadResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<UploadResponse>> UploadImage(IFormFile file)
        {
            try
            {
                // Validate file
                if (file == null || file.Length == 0)
                {
                    return BadRequest(new { error = "No file provided" });
                }

                if (file.Length > MaxFileSize)
                {
                    return BadRequest(new { error = $"File size exceeds maximum allowed size of {MaxFileSize / 1024 / 1024}MB" });
                }

                if (!AllowedImageTypes.Contains(file.ContentType.ToLower()))
                {
                    return BadRequest(new { error = "Invalid file type. Only images are allowed (JPEG, PNG, GIF, WebP)" });
                }

                // Upload to blob storage
                using var stream = file.OpenReadStream();
                var url = await _blobStorageService.UploadImageAsync(file.FileName, file.ContentType, stream);

                _logger.LogInformation("Image uploaded successfully: {FileName} -> {Url}", file.FileName, url);

                return Ok(new UploadResponse
                {
                    Url = url,
                    FileName = file.FileName,
                    ContentType = file.ContentType,
                    Size = file.Length
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading image: {FileName}", file?.FileName);
                return StatusCode(500, new { error = "Failed to upload image" });
            }
        }

        /// <summary>
        /// Upload a document file
        /// </summary>
        [HttpPost("upload-document")]
        [ProducesResponseType(typeof(UploadResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<UploadResponse>> UploadDocument(IFormFile file)
        {
            try
            {
                // Validate file
                if (file == null || file.Length == 0)
                {
                    return BadRequest(new { error = "No file provided" });
                }

                if (file.Length > MaxFileSize)
                {
                    return BadRequest(new { error = $"File size exceeds maximum allowed size of {MaxFileSize / 1024 / 1024}MB" });
                }

                if (!AllowedDocumentTypes.Contains(file.ContentType.ToLower()))
                {
                    return BadRequest(new { error = "Invalid file type. Only PDF and Word documents are allowed" });
                }

                // Upload to blob storage
                using var stream = file.OpenReadStream();
                var url = await _blobStorageService.UploadFileAsync(file.FileName, file.ContentType, stream);

                _logger.LogInformation("Document uploaded successfully: {FileName} -> {Url}", file.FileName, url);

                return Ok(new UploadResponse
                {
                    Url = url,
                    FileName = file.FileName,
                    ContentType = file.ContentType,
                    Size = file.Length
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading document: {FileName}", file?.FileName);
                return StatusCode(500, new { error = "Failed to upload document" });
            }
        }

        /// <summary>
        /// Delete a file from blob storage
        /// </summary>
        [HttpDelete("delete")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult> DeleteFile([FromQuery] string fileUrl)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(fileUrl))
                {
                    return BadRequest(new { error = "File URL is required" });
                }

                var deleted = await _blobStorageService.DeleteFileAsync(fileUrl);

                // ? "Not found" means "successfully deleted state" - return 200 OK
                // We don't care if the blob doesn't exist - that's the desired end state
                if (!deleted)
                {
                    _logger.LogInformation("File was already deleted or does not exist: {Url}", fileUrl);
                }
                else
                {
                    _logger.LogInformation("File deleted successfully: {Url}", fileUrl);
                }

                return Ok(new { message = "File deleted successfully", alreadyDeleted = !deleted });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting file: {Url}", fileUrl);
                return StatusCode(500, new { error = "Failed to delete file" });
            }
        }

        /// <summary>
        /// Get a temporary secure URL for accessing a file
        /// </summary>
        [HttpGet("sas-url")]
        [ProducesResponseType(typeof(SasUrlResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<SasUrlResponse>> GetSasUrl([FromQuery] string fileUrl, [FromQuery] int expiryMinutes = 60)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(fileUrl))
                {
                    return BadRequest(new { error = "File URL is required" });
                }

                var sasUrl = await _blobStorageService.GetSasUrlAsync(fileUrl, expiryMinutes);

                return Ok(new SasUrlResponse
                {
                    SasUrl = sasUrl,
                    ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(expiryMinutes)
                });
            }
            catch (FileNotFoundException)
            {
                return NotFound(new { error = "File not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating SAS URL: {Url}", fileUrl);
                return StatusCode(500, new { error = "Failed to generate SAS URL" });
            }
        }
    }

    public class UploadResponse
    {
        public required string Url { get; set; }
        public required string FileName { get; set; }
        public required string ContentType { get; set; }
        public long Size { get; set; }
    }

    public class SasUrlResponse
    {
        public required string SasUrl { get; set; }
        public DateTimeOffset ExpiresAt { get; set; }
    }
}
