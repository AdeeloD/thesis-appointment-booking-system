using System.ComponentModel.DataAnnotations;

namespace BookingSystem.API.DTOs
{
    public class WorkingHoursDto
    {
        public string Id { get; set; } = string.Empty;
        public string ServiceProviderId { get; set; } = string.Empty;
        public int DayOfWeek { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public bool IsActive { get; set; }
    }

    public class CreateWorkingHoursDto
    {
        [Required]
        [Range(0, 6)]
        public int DayOfWeek { get; set; }

        [Required]
        public string StartTime { get; set; } = string.Empty;

        [Required]
        public string EndTime { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
    }

    public class UpdateWorkingHoursDto
    {
        public string? StartTime { get; set; }

        public string? EndTime { get; set; }

        public bool? IsActive { get; set; }
    }
}