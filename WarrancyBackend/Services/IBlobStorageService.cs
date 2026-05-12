using System;
using System.IO;
using System.Threading.Tasks;

namespace WarrancyBackend.Services
{
    public interface IBlobStorageService
    {
        /// <summary>
        /// Uploads a file to blob storage under a user-scoped folder (user_{userId}/)
        /// </summary>
        /// <param name="fileName">The name of the file</param>
        /// <param name="contentType">The MIME type of the file</param>
        /// <param name="fileStream">The file stream to upload</param>
        /// <param name="userId">The owner's user ID used to scope the blob path</param>
        /// <param name="containerName">Optional container name (defaults to 'warrancy-files')</param>
        /// <returns>The URL of the uploaded blob</returns>
        Task<string> UploadFileAsync(string fileName, string contentType, Stream fileStream, Guid userId, string? containerName = null);

        /// <summary>
        /// Uploads an image to blob storage under a user-scoped folder (user_{userId}/) in the images container
        /// </summary>
        /// <param name="fileName">The name of the image file</param>
        /// <param name="contentType">The MIME type of the image</param>
        /// <param name="fileStream">The image stream to upload</param>
        /// <param name="userId">The owner's user ID used to scope the blob path</param>
        /// <returns>The URL of the uploaded image</returns>
        Task<string> UploadImageAsync(string fileName, string contentType, Stream fileStream, Guid userId);

        /// <summary>
        /// Deletes a file from blob storage
        /// </summary>
        /// <param name="blobUrl">The full URL of the blob to delete</param>
        /// <returns>The number of bytes freed (0 if blob did not exist or deletion failed)</returns>
        Task<long> DeleteFileAsync(string blobUrl);

        /// <summary>
        /// Gets a temporary SAS URL for a blob (for secure download)
        /// </summary>
        /// <param name="blobUrl">The full URL of the blob</param>
        /// <param name="expiryMinutes">How long the SAS URL should be valid (default: 60 minutes)</param>
        /// <returns>A temporary SAS URL</returns>
        Task<string> GetSasUrlAsync(string blobUrl, int expiryMinutes = 60);

        /// <summary>
        /// Downloads the content of a blob as a stream using the backend's storage credentials.
        /// </summary>
        /// <param name="blobUrl">The full URL of the blob</param>
        /// <returns>A tuple of (stream, contentType). Caller is responsible for disposing the stream.</returns>
        Task<(Stream Content, string ContentType)> DownloadStreamAsync(string blobUrl);
    }
}
