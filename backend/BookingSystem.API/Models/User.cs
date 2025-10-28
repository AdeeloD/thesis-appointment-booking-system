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

        // Audit fields
        [StringLength(450)]
        public string? CreatedByUserId { get; set; }

        [StringLength(450)]
        public string? UpdatedByUserId { get; set; }

        // Soft delete
        public bool IsDeleted { get; set; } = false;

        public DateTime? DeletedAt { get; set; }

        [StringLength(450)]
        public string? DeletedByUserId { get; set; }

        // ServiceProvider kapcsolat (NULL ha Customer/Admin)
        // Many:1 - több User tartozhat egy ServiceProvider-hez (owner + team members)
        [ForeignKey("ServiceProvider")]
        public string? ServiceProviderId { get; set; }
        public ServiceProvider? ServiceProvider { get; set; }

        // Team Member specifikus mezők (NULL ha nem TeamMember)
        [StringLength(100)]
        public string? InvitationToken { get; set; }

        public DateTime? InvitedAt { get; set; }

        public DateTime? JoinedAt { get; set; }

        public bool IsInvitationAccepted { get; set; } = false;

        // Navigation properties
        // Guest bookings assigned to this user (ServiceProvider or TeamMember)
        public ICollection<GuestBooking> AssignedGuestBookings { get; set; } = new List<GuestBooking>();
    }

    public enum UserRole
    {
        Admin,
        ServiceProvider,  // Tulajdonos - ServiceProvider profil létrehozója
        TeamMember  // Munkatárs - meghívott felhasználó, ServiceProvider profilhoz tartozik
    }
}