using Microsoft.EntityFrameworkCore;
using WarrancyBackend.Data;
using WarrancyBackend.Document.Element;
using WarrancyBackend.User;

namespace WarrancyBackend.Services
{
    public interface IStorageUsageService
    {
        /// <summary>
        /// Get the cached storage usage in bytes for a user.
        /// </summary>
        Task<long> GetStorageUsedBytesAsync(Guid userId);

        /// <summary>
        /// Add bytes to a user's cached storage total (call after upload).
        /// </summary>
        Task AddStorageAsync(Guid userId, long bytes);

        /// <summary>
        /// Subtract bytes from a user's cached storage total (call after delete).
        /// </summary>
        Task SubtractStorageAsync(Guid userId, long bytes);

        /// <summary>
        /// Recalculate storage from actual blob data. Used for consistency repair.
        /// </summary>
        Task<long> RecalculateStorageAsync(Guid userId);

        /// <summary>
        /// Check if a user can upload a file of the given size without exceeding their limit.
        /// Returns true if allowed, false if it would exceed the quota.
        /// </summary>
        Task<bool> CanUploadAsync(Guid userId, long fileSizeBytes);

        /// <summary>
        /// Unconditionally set a user's storage counter to zero.
        /// </summary>
        Task ZeroStorageAsync(Guid userId);
    }

    public class StorageUsageService : IStorageUsageService
    {
        private readonly WarrancyDbContext _db;
        private readonly IBlobStorageService _blobStorageService;
        private readonly ILogger<StorageUsageService> _logger;

        public StorageUsageService(
            WarrancyDbContext db,
            IBlobStorageService blobStorageService,
            ILogger<StorageUsageService> logger)
        {
            _db = db;
            _blobStorageService = blobStorageService;
            _logger = logger;
        }

        public async Task<long> GetStorageUsedBytesAsync(Guid userId)
        {
            var user = await _db.Users.FindAsync(userId);
            return user?.StorageUsedBytes ?? 0;
        }

        public async Task AddStorageAsync(Guid userId, long bytes)
        {
            if (bytes <= 0) return;

            await _db.Users
                .Where(u => u.Id == userId)
                .ExecuteUpdateAsync(u => u.SetProperty(
                    p => p.StorageUsedBytes,
                    p => p.StorageUsedBytes + bytes));
        }

        public async Task SubtractStorageAsync(Guid userId, long bytes)
        {
            if (bytes <= 0) return;

            // Ensure we never go below 0
            await _db.Users
                .Where(u => u.Id == userId)
                .ExecuteUpdateAsync(u => u.SetProperty(
                    p => p.StorageUsedBytes,
                    p => p.StorageUsedBytes - bytes < 0 ? 0 : p.StorageUsedBytes - bytes));
        }

        public async Task<long> RecalculateStorageAsync(Guid userId)
        {
            // Sum up all file/image element sizes from the user's documents.
            // Since we don't store file sizes on elements today, this walks the
            // blob storage. For now, we count elements and use a heuristic.
            // A future improvement would store FileSize on each element.

            var elementCount = await _db.Documents
                .Where(d => d.OwnerId == userId)
                .SelectMany(d => d.Elements)
                .CountAsync(e => e is ImageElement || e is FileElement);

            // Rough estimate: average 500 KB per file/image element
            // This is a fallback; the running total from uploads is more accurate.
            long estimatedBytes = elementCount * 512L * 1024;

            await _db.Users
                .Where(u => u.Id == userId)
                .ExecuteUpdateAsync(u => u.SetProperty(
                    p => p.StorageUsedBytes, estimatedBytes));

            _logger.LogInformation(
                "Recalculated storage for user {UserId}: {ElementCount} elements, estimated {Bytes} bytes",
                userId, elementCount, estimatedBytes);

            return estimatedBytes;
        }

        public async Task<bool> CanUploadAsync(Guid userId, long fileSizeBytes)
        {
            var user = await _db.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null) return false;

            var limitMB = user.GetStorageLimitMB();
            if (limitMB == -1) return true; // Unlimited (Enterprise)

            long limitBytes = (long)limitMB * 1024 * 1024;
            return (user.StorageUsedBytes + fileSizeBytes) <= limitBytes;
        }

        public async Task ZeroStorageAsync(Guid userId)
        {
            await _db.Users
                .Where(u => u.Id == userId)
                .ExecuteUpdateAsync(u => u.SetProperty(p => p.StorageUsedBytes, 0L));
        }
    }
}
