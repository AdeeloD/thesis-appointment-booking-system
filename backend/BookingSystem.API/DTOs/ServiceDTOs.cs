using System.ComponentModel.DataAnnotations;

namespace BookingSystem.API.DTOs
{
    public class ServiceDto
    {
        public string Id { get; set; } = string.Empty;
        public string ServiceProviderId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int Duration { get; set; }
        public decimal Price { get; set; }
        public bool IsActive { get; set; }
        public string Category { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public ServiceProviderDto? ServiceProvider { get; set; }
    }

    public class CreateServiceDto
    {
        [Required]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue)]
        public int Duration { get; set; }

        [Required]
        [Range(0.01, double.MaxValue)]
        public decimal Price { get; set; }

        [Required]
        [StringLength(100)]
        public string Category { get; set; } = string.Empty;
    }

    public class UpdateServiceDto
    {
        [StringLength(200)]
        public string? Name { get; set; }

        [StringLength(1000)]
        public string? Description { get; set; }

        [Range(1, int.MaxValue)]
        public int? Duration { get; set; }

        [Range(0.01, double.MaxValue)]
        public decimal? Price { get; set; }

        public bool? IsActive { get; set; }

        [StringLength(100)]
        public string? Category { get; set; }
    }

    public class AvailableSlotsDto
    {
        public string Date { get; set; } = string.Empty;
        public List<TimeSlotDto> Slots { get; set; } = new List<TimeSlotDto>();
    }

    public class TimeSlotDto
    {
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public bool IsAvailable { get; set; }
    }
}