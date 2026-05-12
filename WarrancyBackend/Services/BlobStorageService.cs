using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using System;
using System.IO;
using System.Threading.Tasks;

namespace WarrancyBackend.Services
{
    public class BlobStorageService : IBlobStorageService
    {
        private readonly BlobServiceClient _blobServiceClient;
        private readonly string _defaultContainerName;
        private readonly string _imagesContainerName;

        public BlobStorageService(IConfiguration configuration)
        {
            // Try both config paths for flexibility
            var connectionString = configuration["BlobStorage:ConnectionString"] 
                ?? configuration["AzureBlobStorage:ConnectionString"]
                ?? throw new InvalidOperationException("Azure Blob Storage connection string is not configured");

            _blobServiceClient = new BlobServiceClient(connectionString);
            _defaultContainerName = configuration["BlobStorage:DefaultContainerName"] 
                ?? configuration["AzureBlobStorage:DefaultContainerName"] 
                ?? "warrancy-files";
            _imagesContainerName = configuration["BlobStorage:ImagesContainerName"] 
                ?? configuration["AzureBlobStorage:ImagesContainerName"] 
                ?? "warrancy-images";
        }

        public async Task<string> UploadFileAsync(string fileName, string contentType, Stream fileStream, Guid userId, string? containerName = null)
        {
            var container = containerName ?? _defaultContainerName;

            // Ensure container exists (no public access - storage account is private)
            var containerClient = _blobServiceClient.GetBlobContainerClient(container);
            await containerClient.CreateIfNotExistsAsync(PublicAccessType.None);

            // Scope blob under user folder and generate unique name to avoid collisions
            var userFolder = $"user_{userId}";
            var uniqueBlobName = $"{userFolder}/{Guid.NewGuid()}_{fileName}";
            var blobClient = containerClient.GetBlobClient(uniqueBlobName);

            // Upload the file
            var blobHttpHeaders = new BlobHttpHeaders { ContentType = contentType };
            await blobClient.UploadAsync(fileStream, new BlobUploadOptions { HttpHeaders = blobHttpHeaders });

            return blobClient.Uri.ToString();
        }

        public async Task<string> UploadImageAsync(string fileName, string contentType, Stream fileStream, Guid userId)
        {
            return await UploadFileAsync(fileName, contentType, fileStream, userId, _imagesContainerName);
        }

        public async Task<long> DeleteFileAsync(string blobUrl)
        {
            try
            {
                // Strip any SAS query parameters — use only the base blob URI for path parsing
                var uri = new UriBuilder(blobUrl) { Query = string.Empty }.Uri;

                // Extract container name and blob name from URL
                // URL format: https://accountname.blob.core.windows.net/container-name/[user_id/]blob-name
                var pathSegments = uri.AbsolutePath.TrimStart('/').Split('/', 2);
                
                if (pathSegments.Length < 2)
                {
                    System.Diagnostics.Debug.WriteLine($"[BlobStorage] Invalid blob URL format: {blobUrl}");
                    return 0;
                }
                
                var containerName = pathSegments[0];
                var blobName = pathSegments[1];
                
                System.Diagnostics.Debug.WriteLine($"[BlobStorage] Attempting to delete blob: Container={containerName}, Blob={blobName}");
                
                // Get container client with authentication
                var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
                var blobClient = containerClient.GetBlobClient(blobName);

                // Fetch blob size before deletion so the caller can update storage counters accurately
                long contentLength = 0;
                try
                {
                    var props = await blobClient.GetPropertiesAsync();
                    contentLength = props.Value.ContentLength;
                }
                catch { /* blob may not exist yet */ }
                
                // Delete the blob
                var response = await blobClient.DeleteIfExistsAsync();
                
                if (response.Value)
                {
                    System.Diagnostics.Debug.WriteLine($"[BlobStorage] ? Blob deleted successfully: {blobName} ({contentLength} bytes)");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[BlobStorage] ?? Blob not found (may already be deleted): {blobName}");
                }
                
                return response.Value ? contentLength : 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[BlobStorage] ? Error deleting blob: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[BlobStorage] Exception type: {ex.GetType().Name}");
                System.Diagnostics.Debug.WriteLine($"[BlobStorage] Stack trace: {ex.StackTrace}");
                return 0;
            }
        }

        public async Task<string> GetSasUrlAsync(string blobUrl, int expiryMinutes = 60)
        {
            var uri = new Uri(blobUrl);

            // Extract container name and blob name from URL
            var pathSegments = uri.AbsolutePath.TrimStart('/').Split('/', 2);
            if (pathSegments.Length < 2)
            {
                throw new ArgumentException($"Invalid blob URL format: {blobUrl}");
            }

            var containerName = pathSegments[0];
            var blobName = pathSegments[1];

            // Use _blobServiceClient so the BlobClient inherits storage account credentials
            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobName);

            // Check if blob exists
            if (!await blobClient.ExistsAsync())
            {
                throw new FileNotFoundException("Blob not found", blobUrl);
            }

            // Generate SAS token
            var sasBuilder = new BlobSasBuilder
            {
                BlobContainerName = containerName,
                BlobName = blobName,
                Resource = "b",
                StartsOn = DateTimeOffset.UtcNow.AddMinutes(-5),
                ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(expiryMinutes)
            };

            sasBuilder.SetPermissions(BlobSasPermissions.Read);

            var sasUri = blobClient.GenerateSasUri(sasBuilder);
            return sasUri.ToString();
        }

        public async Task<(Stream Content, string ContentType)> DownloadStreamAsync(string blobUrl)
        {
            var uri = new Uri(blobUrl);
            var pathSegments = uri.AbsolutePath.TrimStart('/').Split('/', 2);
            if (pathSegments.Length < 2)
                throw new ArgumentException($"Invalid blob URL format: {blobUrl}");

            var containerClient = _blobServiceClient.GetBlobContainerClient(pathSegments[0]);
            var blobClient = containerClient.GetBlobClient(pathSegments[1]);

            var response = await blobClient.DownloadContentAsync();
            var contentType = response.Value.Details.ContentType ?? "application/octet-stream";
            return (response.Value.Content.ToStream(), contentType);
        }
    }
}
