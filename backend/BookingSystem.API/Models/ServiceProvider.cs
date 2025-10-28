using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookingSystem.API.Models
{
    public class ServiceProvider
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        [ForeignKey("Owner")]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string BusinessName { get; set; } = string.Empty;

        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [StringLength(100)]
        public string City { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string Address { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Phone { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Website { get; set; }

        [StringLength(100)]
        public string Category { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string TaxNumber { get; set; } = string.Empty;

        [StringLength(50)]
        public string LegalForm { get; set; } = string.Empty;

        // Timezone for proper appointment scheduling
        [StringLength(100)]
        public string TimeZone { get; set; } = "UTC";

        public bool IsApproved { get; set; } = false;

        // Audit fields
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [StringLength(450)]
        public string? CreatedByUserId { get; set; }

        [StringLength(450)]
        public string? UpdatedByUserId { get; set; }

        // Soft delete
        public bool IsDeleted { get; set; } = false;

        public DateTime? DeletedAt { get; set; }

        [StringLength(450)]
        public string? DeletedByUserId { get; set; }

        // Navigation properties
        public User Owner { get; set; } = null!;  // 1:1 - Tulajdonos User

        // Backward compatibility - alias for Owner
        [NotMapped]
        public User User => Owner;

        public ICollection<User> TeamMembers { get; set; } = new List<User>();  // 1:N - Munkatársak

        public ICollection<Service> Services { get; set; } = new List<Service>();

        public ICollection<WorkingHours> WorkingHours { get; set; } = new List<WorkingHours>();
    }
}