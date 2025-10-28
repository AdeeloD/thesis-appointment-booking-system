using BookingSystem.API.Data;
using BookingSystem.API.Models;
using Microsoft.EntityFrameworkCore;

namespace BookingSystem.API.Services
{
    public class DataRetentionService : IDataRetentionService
    {
        private readonly BookingSystemContext _context;
        private readonly ILogger<DataRetentionService> _logger;

        public DataRetentionService(BookingSystemContext context, ILogger<DataRetentionService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task CleanupOldDataAsync()
        {
            try
            {
                var retentionDate = DateTime.UtcNow.AddYears(-2);

                // Soft delete old completed/cancelled bookings (GDPR: 2 year retention)
                var oldBookings = await _context.GuestBookings
                    .Where(gb => !gb.IsDeleted &&
                                 (gb.Status == BookingStatus.Completed ||
                                  gb.Status == BookingStatus.Cancelled) &&
                                 gb.AppointmentDate < retentionDate)
                    .ToListAsync();

                foreach (var booking in oldBookings)
                {
                    booking.IsDeleted = true;
                    booking.DeletedAt = DateTime.UtcNow;
                }

                // Delete old processing logs (keep for 1 year)
                var logRetentionDate = DateTime.UtcNow.AddYears(-1);
                var oldLogs = await _context.DataProcessingLogs
                    .Where(log => log.Timestamp < logRetentionDate)
                    .ToListAsync();

                _context.DataProcessingLogs.RemoveRange(oldLogs);

                var deletedCount = await _context.SaveChangesAsync();
                _logger.LogInformation("Data retention cleanup completed. Soft-deleted {BookingCount} bookings, removed {LogCount} logs", 
                    oldBookings.Count, oldLogs.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during data retention cleanup");
                throw;
            }
        }

        public async Task CleanupExpiredExportRequestsAsync()
        {
            try
            {
                var expiredRequests = await _context.DataExportRequests
                    .Where(r => r.ExpiresAt < DateTime.UtcNow)
                    .ToListAsync();

                _context.DataExportRequests.RemoveRange(expiredRequests);

                var deletedCount = await _context.SaveChangesAsync();
                _logger.LogInformation("Removed {Count} expired data export requests", deletedCount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during export request cleanup");
                throw;
            }
        }
    }
}
