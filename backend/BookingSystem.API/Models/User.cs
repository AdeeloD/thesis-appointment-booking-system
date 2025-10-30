using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookingSystem.API.Models
{
    public class User : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        public UserRole Role { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [StringLength(450)]
        public string? CreatedByUserId { get; set; }

        [StringLength(450)]
        public string? UpdatedByUserId { get; set; }

        public bool IsDeleted { get; set; } = false;

        public DateTime? DeletedAt { get; set; }

        [StringLength(450)]
        public string? DeletedByUserId { get; set; }

        [ForeignKey("ServiceProvider")]
        public string? ServiceProviderId { get; set; }
        public ServiceProvider? ServiceProvider { get; set; }

        [StringLength(100)]
        public string? InvitationToken { get; set; }

        public DateTime? InvitedAt { get; set; }

        public DateTime? JoinedAt { get; set; }

        public bool IsInvitationAccepted { get; set; } = false;

        public ICollection<GuestBooking> AssignedGuestBookings { get; set; } = new List<GuestBooking>();
    }

    public enum UserRole
    {
        Admin,
        ServiceProvider,
        TeamMember
    }
}