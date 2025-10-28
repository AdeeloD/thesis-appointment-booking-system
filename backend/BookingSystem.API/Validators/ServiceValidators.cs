using BookingSystem.API.DTOs;
using BookingSystem.API.Constants;
using FluentValidation;

namespace BookingSystem.API.Validators
{
    public class CreateServiceValidator : AbstractValidator<CreateServiceDto>
    {
        public CreateServiceValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Service name is required")
                .MaximumLength(200).WithMessage("Service name must not exceed 200 characters")
                .Matches(@"^[a-zA-Z0-9áéíóöőúüűÁÉÍÓÖŐÚÜŰ\s\-.,&()]+$")
                .WithMessage("Service name contains invalid characters");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters");

            RuleFor(x => x.Duration)
                .GreaterThan(0).WithMessage("Duration must be greater than 0")
                .LessThanOrEqualTo(480).WithMessage("Duration cannot exceed 8 hours (480 minutes)");

            RuleFor(x => x.Price)
                .GreaterThan(0).WithMessage("Price must be greater than 0")
                .LessThanOrEqualTo(1000000).WithMessage("Price cannot exceed 1,000,000");

            RuleFor(x => x.Category)
                .NotEmpty().WithMessage("Category is required")
                .MaximumLength(100).WithMessage("Category must not exceed 100 characters")
                .Must(ServiceCategories.IsValidCategory).WithMessage("Invalid category");
        }
    }

    public class UpdateServiceValidator : AbstractValidator<UpdateServiceDto>
    {
        public UpdateServiceValidator()
        {
            When(x => !string.IsNullOrEmpty(x.Name), () =>
            {
                RuleFor(x => x.Name)
                    .MaximumLength(200).WithMessage("Service name must not exceed 200 characters")
                    .Matches(@"^[a-zA-Z0-9áéíóöőúüűÁÉÍÓÖŐÚÜŰ\s\-.,&()]+$")
                    .WithMessage("Service name contains invalid characters");
            });

            When(x => !string.IsNullOrEmpty(x.Description), () =>
            {
                RuleFor(x => x.Description)
                    .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters");
            });

            When(x => x.Duration.HasValue, () =>
            {
                RuleFor(x => x.Duration!.Value)
                    .GreaterThan(0).WithMessage("Duration must be greater than 0")
                    .LessThanOrEqualTo(480).WithMessage("Duration cannot exceed 8 hours (480 minutes)");
            });

            When(x => x.Price.HasValue, () =>
            {
                RuleFor(x => x.Price!.Value)
                    .GreaterThan(0).WithMessage("Price must be greater than 0")
                    .LessThanOrEqualTo(1000000).WithMessage("Price cannot exceed 1,000,000");
            });

            When(x => !string.IsNullOrEmpty(x.Category), () =>
            {
                RuleFor(x => x.Category)
                    .MaximumLength(100).WithMessage("Category must not exceed 100 characters")
                    .Must(ServiceCategories.IsValidCategory).WithMessage("Invalid category");
            });
        }
    }
}
