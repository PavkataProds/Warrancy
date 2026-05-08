using System;
using System.IO;
using System.Threading.Tasks;

namespace WarrancyApplication.Services
{
    /// <summary>
    /// Service for uploading and managing files in Azure Blob Storage
    /// </summary>
    public interface IBlobStorageService
    {
        /// <summary>
        /// Upload an image to Azure Blob Storage via the backend API
        /// </summary>
        /// <param name="imageStream">The image stream</param>
        /// <param name="fileName">The file name</param>
        /// <returns>The URL of the uploaded image in blob storage</returns>
        Task<string> UploadImageAsync(Stream imageStream, string? fileName);
        
        /// <summary>
        /// Upload a document (PDF, DOC, etc.) to Azure Blob Storage via the backend API
        /// </summary>
        /// <param name="documentStream">The document stream</param>
        /// <param name="fileName">The file name</param>
        /// <returns>The URL of the uploaded document in blob storage</returns>
        Task<string> UploadDocumentAsync(Stream documentStream, string fileName);
        
        /// <summary>
        /// Delete a file from blob storage
        /// </summary>
        /// <param name="fileUrl">The blob storage URL of the file to delete</param>
        /// <returns>True if deletion was successful, false otherwise</returns>
        Task<bool> DeleteFileAsync(string fileUrl);
        
        /// <summary>
        /// Get a temporary SAS URL for secure file access
        /// </summary>
        /// <param name="fileUrl">The blob storage URL</param>
        /// <param name="expiryMinutes">How long the SAS URL should be valid (default 60 minutes)</param>
        /// <returns>A temporary SAS URL for accessing the file</returns>
        Task<string?> GetSasUrlAsync(string fileUrl, int expiryMinutes = 60);
    }
}
