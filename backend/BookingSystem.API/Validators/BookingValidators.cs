using BookingSystem.API.DTOs;
using FluentValidation;

namespace BookingSystem.API.Validators
{

    public class CancelBookingValidator : AbstractValidator<CancelBookingDto>
    {
        public CancelBookingValidator()
        {
            RuleFor(x => x.Reason)
                .MaximumLength(500).WithMessage("Cancellation reason must not exceed 500 characters");
        }
    }
}
