using BookingSystem.API.DTOs;
using FluentValidation;

namespace BookingSystem.API.Validators
{
    public class GuestBookingRequestValidator : AbstractValidator<GuestBookingRequestDto>
    {
        public GuestBookingRequestValidator()
        {
            RuleFor(x => x.CustomerName)
                .NotEmpty().WithMessage("Customer name is required")
                .MaximumLength(100).WithMessage("Customer name must not exceed 100 characters")
                .Matches(@"^[a-zA-ZáéíóöőúüűÁÉÍÓÖŐÚÜŰ\s\-']+$")
                .WithMessage("Customer name contains invalid characters");

            RuleFor(x => x.CustomerEmail)
                .NotEmpty().WithMessage("Customer email is required")
                .EmailAddress().WithMessage("Invalid email format")
                .MaximumLength(200).WithMessage("Email must not exceed 200 characters");

            When(x => !string.IsNullOrEmpty(x.CustomerPhone), () =>
            {
                RuleFor(x => x.CustomerPhone)
                    .Matches(@"^\+?[0-9\s\-()]+$").WithMessage("Invalid phone number format")
                    .MaximumLength(20).WithMessage("Phone must not exceed 20 characters");
            });

            RuleFor(x => x.ServiceId)
                .NotEmpty().WithMessage("Service ID is required")
                .Must(BeValidGuid).WithMessage("Invalid Service ID format");

            RuleFor(x => x.AppointmentDate)
                .NotEmpty().WithMessage("Appointment date is required")
                .GreaterThanOrEqualTo(DateTime.Today).WithMessage("Appointment date cannot be in the past");

            RuleFor(x => x.StartTime)
                .NotEmpty().WithMessage("Start time is required")
                .Matches(@"^([01]?[0-9]|2[0-3]):[0-5][0-9]$")
                .WithMessage("Invalid time format. Use HH:mm format");

            RuleFor(x => x.Notes)
                .MaximumLength(1000).WithMessage("Notes must not exceed 1000 characters");
        }

        private bool BeValidGuid(string value)
        {
            return Guid.TryParse(value, out _);
        }
    }
}
