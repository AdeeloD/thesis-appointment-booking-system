using System.ComponentModel.DataAnnotations;

namespace BookingSystem.API.DTOs
{
    public class MainServiceCategoriesDto
    {
        public string Id { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        
    }

    public class CreateMainServiceCategoriesDto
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

    public class UpdateMainServiceCategoriesDto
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


}