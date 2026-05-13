using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
#if IOS
using Foundation;
using UIKit;
#endif

namespace WarrancyApplication.Services
{
    /// <summary>
    /// Service implementation for Azure Blob Storage operations via backend API
    /// </summary>
    public class BlobStorageService : BaseApiClient, IBlobStorageService
    {
        public BlobStorageService() : base()
        {
            Debug.WriteLine("[Frontend] BlobStorageService initialized");
        }

        /// <summary>
        /// Upload an image to Azure Blob Storage
        /// </summary>
        public async Task<string> UploadImageAsync(Stream imageStream, string? fileName)
        {
            try
            {
                // Normalize filename - iOS camera may return filenames without extension or with .heic
                fileName = NormalizeImageFileName(fileName);
                Debug.WriteLine($"[Frontend] Uploading image: {fileName}");

                // On iOS, camera captures may arrive as HEIC/HEIF data regardless of the file
                // extension because MAUI 9 does not always transcode them.  Also, iOS's
                // NSUrlSessionHandler requires a stream with a known Content-Length; a temp-file
                // stream from CapturePhotoAsync may not expose one, which corrupts the multipart
                // body.  Decode + re-encode as JPEG here so we always send a well-known format
                // with a precise length.
                (imageStream, fileName) = await PrepareImageForUploadAsync(imageStream, fileName);

                // Check if user is authenticated first
                var token = await _authService.GetAuthTokenAsync();
                if (string.IsNullOrEmpty(token))
                {
                    Debug.WriteLine("[Frontend] ERROR: No authentication token available");
                    throw new UnauthorizedAccessException("You must be logged in to upload images. Please sign in and try again.");
                }
                
                await EnsureAuthenticatedAsync();

                // Create multipart form data
                using var content = new MultipartFormDataContent();
                var streamContent = new StreamContent(imageStream);
                
                // Set content type based on file extension
                var contentType = GetContentType(fileName);
                streamContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
                Debug.WriteLine($"[Frontend] Content-Type: {contentType}");
                
                content.Add(streamContent, "file", fileName);

                // Upload to API
                Debug.WriteLine($"[Frontend] Sending request to: {_baseUrl}/api/blobstorage/upload-image");
                var response = await _client.PostAsync("/api/blobstorage/upload-image", content);
                var responseContent = await response.Content.ReadAsStringAsync();
                
                Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
                Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<UploadResponse>(_jsonOptions);
                    if (result?.Url == null)
                    {
                        throw new Exception("Upload succeeded but no URL was returned");
                    }
                    
                    Debug.WriteLine($"[Frontend] Image uploaded successfully: {result.Url}");
                    return result.Url;
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    Debug.WriteLine("[Frontend] ERROR: 401 Unauthorized - Authentication failed");
                    throw new UnauthorizedAccessException("Authentication failed. Please sign out and sign in again.");
                }
                else
                {
                    Debug.WriteLine($"[Frontend] ERROR: Upload failed with status {response.StatusCode}");
                    Debug.WriteLine($"[Frontend] Error response: {responseContent}");
                    throw new Exception($"Upload failed: {response.StatusCode} - {responseContent}");
                }
            }
            catch (UnauthorizedAccessException)
            {
                throw; // Re-throw auth exceptions as-is
            }
            catch (TaskCanceledException ex)
            {
                // Request was cancelled (e.g., user navigated away) - return null gracefully
                Debug.WriteLine($"[Frontend] Upload request cancelled: {ex.Message}");
                return string.Empty;
            }
            catch (OperationCanceledException ex)
            {
                // Operation was cancelled - return empty gracefully
                Debug.WriteLine($"[Frontend] Upload operation cancelled: {ex.Message}");
                return string.Empty;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Frontend] Upload error: {ex.Message}");
                Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
                throw new Exception($"Failed to upload image: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Upload a document to Azure Blob Storage
        /// </summary>
        public async Task<string> UploadDocumentAsync(Stream documentStream, string fileName)
        {
            try
            {
                Debug.WriteLine($"[Frontend] Uploading document: {fileName}");
                await EnsureAuthenticatedAsync();

                using var content = new MultipartFormDataContent();
                var streamContent = new StreamContent(documentStream);
                
                var contentType = GetContentType(fileName);
                streamContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
                Debug.WriteLine($"[Frontend] Content-Type: {contentType}");
                
                content.Add(streamContent, "file", fileName);

                Debug.WriteLine($"[Frontend] Sending request to: {_baseUrl}/api/blobstorage/upload-document");
                var response = await _client.PostAsync("/api/blobstorage/upload-document", content);
                var responseContent = await response.Content.ReadAsStringAsync();
                
                Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
                Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<UploadResponse>(_jsonOptions);
                    if (result?.Url == null)
                    {
                        throw new Exception("Upload succeeded but no URL was returned");
                    }
                    
                    Debug.WriteLine($"[Frontend] Document uploaded successfully: {result.Url}");
                    return result.Url;
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    throw new Exception($"Upload failed: {response.StatusCode} - {error}");
                }
            }
            catch (TaskCanceledException ex)
            {
                Debug.WriteLine($"[Frontend] Document upload request cancelled: {ex.Message}");
                return string.Empty;
            }
            catch (OperationCanceledException ex)
            {
                Debug.WriteLine($"[Frontend] Document upload operation cancelled: {ex.Message}");
                return string.Empty;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Frontend] Document upload error: {ex.Message}");
                Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
                throw new Exception($"Failed to upload document: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Delete a file from blob storage
        /// </summary>
        public async Task<bool> DeleteFileAsync(string fileUrl)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(fileUrl))
                {
                    Debug.WriteLine("[Frontend] DeleteFileAsync: fileUrl is null or empty");
                    return false;
                }

                Debug.WriteLine($"[Frontend] Deleting file: {fileUrl}");
                await EnsureAuthenticatedAsync();

                var encodedUrl = Uri.EscapeDataString(fileUrl);
                var response = await _client.DeleteAsync($"/api/blobstorage/delete?fileUrl={encodedUrl}");
                
                Debug.WriteLine($"[Frontend] Delete Response Status: {response.StatusCode}");

                if (response.IsSuccessStatusCode)
                {
                    Debug.WriteLine("[Frontend] File deleted successfully");
                    return true;
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine($"[Frontend] Delete failed: {error}");
                    return false;
                }
            }
            catch (TaskCanceledException ex)
            {
                Debug.WriteLine($"[Frontend] Delete request cancelled: {ex.Message}");
                return false;
            }
            catch (OperationCanceledException ex)
            {
                Debug.WriteLine($"[Frontend] Delete operation cancelled: {ex.Message}");
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Frontend] Delete error: {ex.Message}");
                Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
                return false;
            }
        }

        /// <summary>
        /// Get a temporary SAS URL for secure file access
        /// </summary>
        public async Task<string?> GetSasUrlAsync(string fileUrl, int expiryMinutes = 60)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(fileUrl))
                {
                    Debug.WriteLine("[Frontend] GetSasUrlAsync: fileUrl is null or empty");
                    return null;
                }

                Debug.WriteLine($"[Frontend] Getting SAS URL for: {fileUrl}");
                await EnsureAuthenticatedAsync();

                var encodedUrl = Uri.EscapeDataString(fileUrl);
                var response = await _client.GetAsync($"/api/blobstorage/sas-url?fileUrl={encodedUrl}&expiryMinutes={expiryMinutes}");
                
                Debug.WriteLine($"[Frontend] SAS URL Response Status: {response.StatusCode}");

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<SasUrlResponse>(_jsonOptions);
                    Debug.WriteLine($"[Frontend] SAS URL generated successfully");
                    return result?.SasUrl;
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine($"[Frontend] SAS URL generation failed: {error}");
                    return null;
                }
            }
            catch (TaskCanceledException ex)
            {
                Debug.WriteLine($"[Frontend] SAS URL request cancelled: {ex.Message}");
                return null;
            }
            catch (OperationCanceledException ex)
            {
                Debug.WriteLine($"[Frontend] SAS URL operation cancelled: {ex.Message}");
                return null;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Frontend] SAS URL error: {ex.Message}");
                Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
                return null;
            }
        }

        /// <summary>
        /// Ensures the image stream contains JPEG data and the filename reflects that.
        /// On iOS, camera captures can be HEIC/HEIF even when MAUI reports them as JPEG.
        /// We decode with UIImage and re-encode at 85% quality so the backend always
        /// receives a proper JPEG with a known Content-Length.
        /// On other platforms, the stream is copied into a MemoryStream so the handler
        /// always has a seekable, length-aware stream.
        /// </summary>
        internal static async Task<(Stream Stream, string FileName)> PrepareImageForUploadAsync(
            Stream imageStream, string fileName)
        {
#if IOS
            try
            {
                using var ms = new MemoryStream();
                await imageStream.CopyToAsync(ms);
                var bytes = ms.ToArray();

                var nsData = NSData.FromArray(bytes);
                var uiImage = UIImage.LoadFromData(nsData);
                if (uiImage != null)
                {
                    var jpegData = uiImage.AsJPEG(0.85f);
                    if (jpegData != null)
                    {
                        var jpegBytes = jpegData.ToArray();
                        var jpegName = Path.GetFileNameWithoutExtension(fileName) + ".jpg";
                        Debug.WriteLine($"[Frontend] iOS: re-encoded image to JPEG ({jpegBytes.Length} bytes) as {jpegName}");
                        return (new MemoryStream(jpegBytes), jpegName);
                    }
                }

                // UIImage conversion failed; fall back to the raw bytes in a MemoryStream
                Debug.WriteLine("[Frontend] iOS: UIImage conversion returned null, using raw bytes");
                return (new MemoryStream(bytes), fileName);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Frontend] iOS JPEG conversion failed: {ex.Message} - uploading original");
                if (imageStream.CanSeek) imageStream.Seek(0, SeekOrigin.Begin);
                return (imageStream, fileName);
            }
#else
            // Non-iOS: buffer into MemoryStream so the handler always has a known Content-Length
            var buffer = new MemoryStream();
            await imageStream.CopyToAsync(buffer);
            buffer.Position = 0;
            return (buffer, fileName);
#endif
        }

        /// <summary>
        /// Normalizes an image filename to ensure it has a proper extension.
        /// iOS camera can return filenames without an extension or with .heic/.heif
        /// which the backend rejects.
        /// </summary>
        private static string NormalizeImageFileName(string? fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return $"photo_{DateTime.UtcNow.Ticks}.jpg";
            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            if (ext is ".heic" or ".heif" || string.IsNullOrEmpty(ext))
                return Path.GetFileNameWithoutExtension(fileName) + ".jpg";
            return fileName;
        }

        /// <summary>
        /// Get the appropriate Content-Type header based on file extension
        /// </summary>
        private string GetContentType(string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            return extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                ".bmp" => "image/bmp",
                ".svg" => "image/svg+xml",
                ".heic" or ".heif" => "image/jpeg",  // iOS camera - MAUI reads these as JPEG
                ".pdf" => "application/pdf",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".xls" => "application/vnd.ms-excel",
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ".txt" => "text/plain",
                ".csv" => "text/csv",
                ".zip" => "application/zip",
                _ => "application/octet-stream"
            };
        }
    }

    /// <summary>
    /// DTO for upload response from backend
    /// </summary>
    public class UploadResponse
    {
        public required string Url { get; set; }
        public required string FileName { get; set; }
        public required string ContentType { get; set; }
        public long Size { get; set; }
    }

    /// <summary>
    /// DTO for SAS URL response from backend
    /// </summary>
    public class SasUrlResponse
    {
        public required string SasUrl { get; set; }
        public DateTime ExpiresAt { get; set; }
    }
}
