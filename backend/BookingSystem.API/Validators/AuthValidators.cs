using BookingSystem.API.DTOs;
using BookingSystem.API.Constants;
using FluentValidation;
using BookingSystem.API.Models;

namespace BookingSystem.API.Validators
{
    public class LoginRequestValidator : AbstractValidator<LoginRequestDto>
    {
        public LoginRequestValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required")
                .EmailAddress().WithMessage("Invalid email format")
                .MaximumLength(255).WithMessage("Email must not exceed 255 characters");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password is required")
                .MaximumLength(100).WithMessage("Password must not exceed 100 characters");
        }
    }

    public class RegisterRequestValidator : AbstractValidator<RegisterRequestDto>
    {
        public RegisterRequestValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required")
                .EmailAddress().WithMessage("Invalid email format")
                .MaximumLength(255).WithMessage("Email must not exceed 255 characters");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password is required")
                .MinimumLength(12).WithMessage("Password must be at least 12 characters")
                .MaximumLength(100).WithMessage("Password must not exceed 100 characters")
                .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter")
                .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter")
                .Matches(@"[0-9]").WithMessage("Password must contain at least one digit")
                .Matches(@"[\W_]").WithMessage("Password must contain at least one non-alphanumeric character");

            RuleFor(x => x.FirstName)
                .NotEmpty().WithMessage("First name is required")
                .MaximumLength(100).WithMessage("First name must not exceed 100 characters")
                .Matches(@"^[a-zA-ZáéíóöőúüűÁÉÍÓÖŐÚÜŰ\s\-']+$").WithMessage("First name contains invalid characters");

            RuleFor(x => x.LastName)
                .NotEmpty().WithMessage("Last name is required")
                .MaximumLength(100).WithMessage("Last name must not exceed 100 characters")
                .Matches(@"^[a-zA-ZáéíóöőúüűÁÉÍÓÖŐÚÜŰ\s\-']+$").WithMessage("Last name contains invalid characters");

            RuleFor(x => x.Role)
                .IsInEnum().WithMessage("Invalid role specified")
                .Must(r => r != UserRole.Admin).WithMessage("Cannot register as Admin.");


            When(x => x.Role == Models.UserRole.ServiceProvider, () =>
            {
                RuleFor(x => x.CompanyName)
                    .NotEmpty().WithMessage("Company name is required for service providers")
                    .MaximumLength(200).WithMessage("Company name must not exceed 200 characters");

                RuleFor(x => x.CompanyCity)
                    .NotEmpty().WithMessage("Company city is required for service providers")
                    .MaximumLength(100).WithMessage("Company city must not exceed 100 characters");

                RuleFor(x => x.CompanyAddress)
                    .NotEmpty().WithMessage("Company address is required for service providers")
                    .MaximumLength(300).WithMessage("Company address must not exceed 300 characters");

                RuleFor(x => x.CompanyPhone)
                    .NotEmpty().WithMessage("Company phone is required for service providers")
                    .Matches(@"^\+?[0-9\s\-()]+$").WithMessage("Invalid phone number format")
                    .MaximumLength(20).WithMessage("Phone number must not exceed 20 characters");

                RuleFor(x => x.CompanyCategory)
                    .NotEmpty().WithMessage("Company category is required for service providers")
                    .Must(category => category != null && ServiceCategories.IsValidCategory(category)).WithMessage("Invalid category");

                RuleFor(x => x.TaxNumber)
                    .MaximumLength(50).WithMessage("Tax number must not exceed 50 characters");

                RuleFor(x => x.LegalForm)
                    .MaximumLength(50).WithMessage("Legal form must not exceed 50 characters");
            });
        }
    }
}