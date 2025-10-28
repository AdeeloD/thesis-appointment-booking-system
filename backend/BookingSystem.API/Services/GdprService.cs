using BookingSystem.API.Data;
using BookingSystem.API.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace BookingSystem.API.Services
{
    public class GdprService : IGdprService
    {
        private readonly BookingSystemContext _context;
        private readonly ILogger<GdprService> _logger;

        public GdprService(BookingSystemContext context, ILogger<GdprService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task LogDataProcessingAsync(string userId, string action, string dataType, string details, string ipAddress, string userAgent)
        {
            var log = new DataProcessingLog
            {
                UserId = userId,
                Action = action,
                DataType = dataType,
                Details = details,
                IpAddress = ipAddress,
                UserAgent = userAgent,
                Timestamp = DateTime.UtcNow
            };

            _context.DataProcessingLogs.Add(log);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Data processing logged: {Action} {DataType} for user {UserId}", action, dataType, userId);
        }

        public async Task<DataExportRequest> RequestDataExportAsync(string userId)
        {
            // Check if there's already a pending request
            var existingRequest = await _context.DataExportRequests
                .Where(r => r.UserId == userId && r.Status == "Pending")
                .FirstOrDefaultAsync();

            if (existingRequest != null)
            {
                return existingRequest;
            }

            var request = new DataExportRequest
            {
                UserId = userId,
                RequestedAt = DateTime.UtcNow,
                Status = "Pending",
                ExpiresAt = DateTime.UtcNow.AddDays(30)
            };

            _context.DataExportRequests.Add(request);
            await _context.SaveChangesAsync();

            // Log the request
            await LogDataProcessingAsync(userId, "EXPORT_REQUEST", "Profile", "User requested data export", "", "");

            // Start background processing
            _ = Task.Run(async () => await ProcessDataExportAsync(request.Id));

            return request;
        }

        public async Task<byte[]> GenerateDataExportAsync(string userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                throw new InvalidOperationException("User not found");

            var export = new UserDataExport();

            // Profile data
            export.Profile = new UserProfile
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email ?? "",
                Role = user.Role.ToString(),
                CreatedAt = user.CreatedAt,
                IsActive = user.IsActive
            };

            // Guest Bookings data - users no longer have customer bookings, only service providers
            export.Bookings = new List<BookingData>();

            // Service Provider data (if applicable)
            var serviceProvider = await _context.ServiceProviders
                .Include(sp => sp.Services)
                .FirstOrDefaultAsync(sp => sp.UserId == userId);

            if (serviceProvider != null)
            {
                export.ServiceProvider = new ServiceProviderData
                {
                    Id = serviceProvider.Id,
                    BusinessName = serviceProvider.BusinessName,
                    Description = serviceProvider.Description,
                    Address = serviceProvider.Address,
                    Phone = serviceProvider.Phone,
                    Website = serviceProvider.Website,
                    IsApproved = serviceProvider.IsApproved,
                    CreatedAt = serviceProvider.CreatedAt
                };

                export.Services = serviceProvider.Services.Select(s => new ServiceData
                {
                    Id = s.Id,
                    Name = s.Name,
                    Description = s.Description,
                    Duration = s.Duration,
                    Price = s.Price,
                    Category = s.Category,
                    IsActive = s.IsActive,
                    CreatedAt = s.CreatedAt
                }).ToList();
            }

            // Consent records
            export.Consents = await _context.ConsentRecords
                .Where(c => c.UserId == userId)
                .OrderByDescending(c => c.ConsentedAt)
                .ToListAsync();

            // Processing logs (last 100 entries)
            export.ProcessingLogs = await _context.DataProcessingLogs
                .Where(l => l.UserId == userId)
                .OrderByDescending(l => l.Timestamp)
                .Take(100)
                .ToListAsync();

            var jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            var jsonString = JsonSerializer.Serialize(export, jsonOptions);
            return System.Text.Encoding.UTF8.GetBytes(jsonString);
        }

        public async Task<bool> DeleteUserDataAsync(string userId, string reason)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            
            try
            {
                // Log the deletion request
                await LogDataProcessingAsync(userId, "DELETE_REQUEST", "Profile", $"User requested data deletion. Reason: {reason}", "", "");

                // Users no longer have customer bookings - only guest bookings exist

                // Delete or anonymize service provider data
                var serviceProvider = await _context.ServiceProviders
                    .Include(sp => sp.Services)
                    .FirstOrDefaultAsync(sp => sp.UserId == userId);

                if (serviceProvider != null)
                {
                    // Check if there are active guest bookings
                    var activeGuestBookingIds = await _context.GuestBookings
                        .Where(gb => serviceProvider.Services.Select(s => s.Id).Contains(gb.ServiceId)
                            && (gb.Status == BookingStatus.Confirmed || gb.Status == BookingStatus.Pending))
                        .Select(gb => gb.Id)
                        .ToListAsync();

                    if (activeGuestBookingIds.Any())
                    {
                        // Anonymize instead of delete to preserve booking integrity
                        serviceProvider.BusinessName = "[Deleted Service Provider]";
                        serviceProvider.Description = "[Account deleted by user]";
                        serviceProvider.Address = "[Deleted]";
                        serviceProvider.Phone = "[Deleted]";
                        serviceProvider.Website = null;
                        serviceProvider.IsApproved = false;
                    }
                    else
                    {
                        // Safe to delete - no active bookings
                        _context.Services.RemoveRange(serviceProvider.Services);
                        _context.ServiceProviders.Remove(serviceProvider);
                    }
                }

                // Delete consent records
                var consents = await _context.ConsentRecords.Where(c => c.UserId == userId).ToListAsync();
                _context.ConsentRecords.RemoveRange(consents);

                // Delete export requests
                var exports = await _context.DataExportRequests.Where(e => e.UserId == userId).ToListAsync();
                _context.DataExportRequests.RemoveRange(exports);

                // Delete processing logs (keep for audit trail - optional based on requirements)
                var logs = await _context.DataProcessingLogs.Where(l => l.UserId == userId).ToListAsync();
                _context.DataProcessingLogs.RemoveRange(logs);

                // Finally, delete the user account
                var user = await _context.Users.FindAsync(userId);
                if (user != null)
                {
                    _context.Users.Remove(user);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                _logger.LogInformation("User data deleted successfully for user {UserId}", userId);
                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to delete user data for user {UserId}", userId);
                return false;
            }
        }

        public async Task RecordConsentAsync(string userId, string consentType, bool isConsented, string ipAddress)
        {
            var consent = new ConsentRecord
            {
                UserId = userId,
                ConsentType = consentType,
                IsConsented = isConsented,
                ConsentedAt = DateTime.UtcNow,
                IpAddress = ipAddress,
                ConsentVersion = "1.0"
            };

            _context.ConsentRecords.Add(consent);
            await _context.SaveChangesAsync();

            await LogDataProcessingAsync(userId, "CONSENT", consentType, $"Consent {(isConsented ? "given" : "withdrawn")}", ipAddress, "");
        }

        public async Task<List<ConsentRecord>> GetUserConsentsAsync(string userId)
        {
            return await _context.ConsentRecords
                .Where(c => c.UserId == userId)
                .OrderByDescending(c => c.ConsentedAt)
                .ToListAsync();
        }

        public async Task<List<DataProcessingLog>> GetUserDataProcessingLogsAsync(string userId, int page = 1, int pageSize = 50)
        {
            return await _context.DataProcessingLogs
                .Where(l => l.UserId == userId)
                .OrderByDescending(l => l.Timestamp)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        private async Task ProcessDataExportAsync(string requestId)
        {
            var request = await _context.DataExportRequests.FindAsync(requestId);
            if (request == null) return;

            try
            {
                request.Status = "Processing";
                await _context.SaveChangesAsync();

                var exportData = await GenerateDataExportAsync(request.UserId);
                
                // In a real application, you would save this to a secure file storage
                // For now, we'll just mark it as completed
                request.Status = "Completed";
                request.CompletedAt = DateTime.UtcNow;
                request.FileUrl = $"/api/gdpr/export/{request.Id}"; // Virtual URL for download

                await _context.SaveChangesAsync();

                _logger.LogInformation("Data export completed for request {RequestId}", requestId);
            }
            catch (Exception ex)
            {
                request.Status = "Failed";
                await _context.SaveChangesAsync();
                
                _logger.LogError(ex, "Data export failed for request {RequestId}", requestId);
            }
        }
    }
}