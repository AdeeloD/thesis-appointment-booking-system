using BookingSystem.API.Models;

namespace BookingSystem.API.Services
{
    public interface IGdprService
    {
        Task LogDataProcessingAsync(string userId, string action, string dataType, string details, string ipAddress, string userAgent);
        Task<DataExportRequest> RequestDataExportAsync(string userId);
        Task<byte[]> GenerateDataExportAsync(string userId);
        Task<bool> DeleteUserDataAsync(string userId, string reason);
        Task RecordConsentAsync(string userId, string consentType, bool isConsented, string ipAddress);
        Task<List<ConsentRecord>> GetUserConsentsAsync(string userId);
        Task<List<DataProcessingLog>> GetUserDataProcessingLogsAsync(string userId, int page = 1, int pageSize = 50);
    }

    public class UserDataExport
    {
        public UserProfile Profile { get; set; } = new();
        public List<BookingData> Bookings { get; set; } = new();
        public List<ServiceData> Services { get; set; } = new();
        public ServiceProviderData? ServiceProvider { get; set; }
        public List<ConsentRecord> Consents { get; set; } = new();
        public List<DataProcessingLog> ProcessingLogs { get; set; } = new();
        public DateTime ExportGeneratedAt { get; set; } = DateTime.UtcNow;
        public string ExportVersion { get; set; } = "1.0";
    }

    public class UserProfile
    {
        public string Id { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }
    }

    public class BookingData
    {
        public string Id { get; set; } = string.Empty;
        public DateTime AppointmentDate { get; set; }
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public string? CancellationReason { get; set; }
        public DateTime CreatedAt { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public string ServiceProviderName { get; set; } = string.Empty;
    }

    public class ServiceData
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int Duration { get; set; }
        public decimal Price { get; set; }
        public string Category { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class ServiceProviderData
    {
        public string Id { get; set; } = string.Empty;
        public string BusinessName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string? Website { get; set; }
        public bool IsApproved { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}