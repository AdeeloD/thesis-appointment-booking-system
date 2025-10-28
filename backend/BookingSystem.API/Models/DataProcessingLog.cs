using System.ComponentModel.DataAnnotations;

namespace BookingSystem.API.Models
{
    public class DataProcessingLog
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();
        
        [Required]
        public string UserId { get; set; } = string.Empty;
        
        [Required]
        [StringLength(50)]
        public string Action { get; set; } = string.Empty; // "CREATE", "READ", "UPDATE", "DELETE", "EXPORT"
        
        [Required]
        [StringLength(100)]
        public string DataType { get; set; } = string.Empty; // "Profile", "Booking", "Service", etc.
        
        [StringLength(2000)]
        public string Details { get; set; } = string.Empty;
        
        [StringLength(45)]
        public string IpAddress { get; set; } = string.Empty;
        
        [StringLength(500)]
        public string UserAgent { get; set; } = string.Empty;
        
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        
        // Navigation property
        public User User { get; set; } = null!;
    }

    public class DataExportRequest
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();
        
        [Required]
        public string UserId { get; set; } = string.Empty;
        
        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime? CompletedAt { get; set; }
        
        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Pending"; // "Pending", "Processing", "Completed", "Failed"
        
        [StringLength(500)]
        public string? FileUrl { get; set; }
        
        public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddDays(30);
        
        // Navigation property
        public User User { get; set; } = null!;
    }

    public class ConsentRecord
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string ConsentType { get; set; } = string.Empty; // "DataProcessing", "Marketing", "Analytics"

        public bool IsConsented { get; set; }

        public DateTime ConsentedAt { get; set; } = DateTime.UtcNow;

        [StringLength(45)]
        public string IpAddress { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string ConsentVersion { get; set; } = "1.0";

        // Navigation property
        public User User { get; set; } = null!;
    }
}