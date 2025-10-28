using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookingSystem.API.Models
{
    public class GuestBooking
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        [StringLength(100)]
        public string CustomerName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(200)]
        public string CustomerEmail { get; set; } = string.Empty;

        [StringLength(20)]
        public string? CustomerPhone { get; set; }

        [Required]
        [ForeignKey("Service")]
        public string ServiceId { get; set; } = string.Empty;

        [ForeignKey("AssignedToUser")]
        public string? AssignedToUserId { get; set; }  // Ki fogadta el a foglalást (ServiceProvider vagy TeamMember)

        [Required]
        public DateTime AppointmentDate { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        [Required]
        public BookingStatus Status { get; set; } = BookingStatus.Pending;

        [StringLength(1000)]
        public string? Notes { get; set; }

        [StringLength(500)]
        public string? CancellationReason { get; set; }

        [StringLength(500)]
        public string? RejectionReason { get; set; }

        // Store the price at booking time for historical accuracy
        [Required]
        [Range(0.01, double.MaxValue)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal BookedPrice { get; set; }

        // Audit fields
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [StringLength(450)]
        public string? UpdatedByUserId { get; set; }

        // Soft delete
        public bool IsDeleted { get; set; } = false;

        public DateTime? DeletedAt { get; set; }

        // Navigation properties
        public Service Service { get; set; } = null!;

        public User? AssignedToUser { get; set; }  // Ki fogadta el (tulajdonos vagy munkatárs)
    }

    public enum BookingStatus
    {
        Pending,
        Confirmed,
        Rejected,
        Cancelled,
        Completed
    }
}