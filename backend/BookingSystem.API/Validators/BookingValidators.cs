using BookingSystem.API.DTOs;
using FluentValidation;

namespace BookingSystem.API.Validators
{
    // NOTE: CreateBookingValidator and UpdateBookingValidator removed
    // System uses GuestBookingRequestValidator instead (see GuestBookingValidators.cs)
    // Legacy booking system removed in migration 20251009200605

    public class CancelBookingValidator : AbstractValidator<CancelBookingDto>
    {
        public CancelBookingValidator()
        {
            RuleFor(x => x.Reason)
                .MaximumLength(500).WithMessage("Cancellation reason must not exceed 500 characters");
        }
    }
}
