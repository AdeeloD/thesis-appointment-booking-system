using System.ComponentModel.DataAnnotations;
using BookingSystem.API.Models;

namespace BookingSystem.API.DTOs
{
    public class ServiceProviderDto
    {
        public string Id { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string BusinessName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string? Website { get; set; }
        public string Category { get; set; } = string.Empty;
        public string TaxNumber { get; set; } = string.Empty;
        public string LegalForm { get; set; } = string.Empty;
        public bool IsApproved { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        // Removed User property to avoid circular reference
        public string UserEmail { get; set; } = string.Empty;
        public string UserFirstName { get; set; } = string.Empty;
        public string UserLastName { get; set; } = string.Empty;
        public List<ServiceDto> Services { get; set; } = new List<ServiceDto>();
        public List<WorkingHoursDto> WorkingHours { get; set; } = new List<WorkingHoursDto>();
    }

    public class CreateServiceProviderDto
    {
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

        [StringLength(50)]
        public string TaxNumber { get; set; } = string.Empty;

        [StringLength(50)]
        public string LegalForm { get; set; } = string.Empty;
    }

    public class UpdateServiceProviderDto
    {
        [StringLength(200)]
        public string? BusinessName { get; set; }

        [StringLength(1000)]
        public string? Description { get; set; }

        [StringLength(500)]
        public string? Address { get; set; }

        [StringLength(20)]
        public string? Phone { get; set; }

        [StringLength(200)]
        public string? Website { get; set; }

        [StringLength(100)]
        public string? Category { get; set; }
    }
}