using BookingSystem.API.DTOs;
using FluentValidation;

namespace BookingSystem.API.Validators
{
    public class CreateServiceProviderValidator : AbstractValidator<CreateServiceProviderDto>
    {
        public CreateServiceProviderValidator()
        {
            RuleFor(x => x.BusinessName)
                .NotEmpty().WithMessage("Business name is required")
                .MaximumLength(200).WithMessage("Business name must not exceed 200 characters");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters");

            RuleFor(x => x.City)
                .MaximumLength(100).WithMessage("City must not exceed 100 characters");

            RuleFor(x => x.Address)
                .NotEmpty().WithMessage("Address is required")
                .MaximumLength(500).WithMessage("Address must not exceed 500 characters");

            RuleFor(x => x.Phone)
                .NotEmpty().WithMessage("Phone is required")
                .Matches(@"^\+?[0-9\s\-()]+$").WithMessage("Invalid phone number format")
                .MaximumLength(20).WithMessage("Phone must not exceed 20 characters");

            When(x => !string.IsNullOrEmpty(x.Website), () =>
            {
                RuleFor(x => x.Website)
                    .Must(BeValidUrl).WithMessage("Invalid website URL")
                    .MaximumLength(200).WithMessage("Website URL must not exceed 200 characters");
            });

            RuleFor(x => x.TaxNumber)
                .MaximumLength(50).WithMessage("Tax number must not exceed 50 characters");

            RuleFor(x => x.LegalForm)
                .MaximumLength(50).WithMessage("Legal form must not exceed 50 characters");
        }

        private bool BeValidUrl(string? url)
        {
            if (string.IsNullOrEmpty(url)) return true;
            return Uri.TryCreate(url, UriKind.Absolute, out var uriResult) &&
                   (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps);
        }
    }

    public class UpdateServiceProviderValidator : AbstractValidator<UpdateServiceProviderDto>
    {
        public UpdateServiceProviderValidator()
        {
            When(x => !string.IsNullOrEmpty(x.BusinessName), () =>
            {
                RuleFor(x => x.BusinessName)
                    .MaximumLength(200).WithMessage("Business name must not exceed 200 characters");
            });

            When(x => !string.IsNullOrEmpty(x.Description), () =>
            {
                RuleFor(x => x.Description)
                    .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters");
            });

            When(x => !string.IsNullOrEmpty(x.Address), () =>
            {
                RuleFor(x => x.Address)
                    .MaximumLength(500).WithMessage("Address must not exceed 500 characters");
            });

            When(x => !string.IsNullOrEmpty(x.Phone), () =>
            {
                RuleFor(x => x.Phone)
                    .Matches(@"^\+?[0-9\s\-()]+$").WithMessage("Invalid phone number format")
                    .MaximumLength(20).WithMessage("Phone must not exceed 20 characters");
            });

            When(x => !string.IsNullOrEmpty(x.Website), () =>
            {
                RuleFor(x => x.Website)
                    .Must(BeValidUrl).WithMessage("Invalid website URL")
                    .MaximumLength(200).WithMessage("Website URL must not exceed 200 characters");
            });

            When(x => !string.IsNullOrEmpty(x.Category), () =>
            {
                RuleFor(x => x.Category)
                    .MaximumLength(100).WithMessage("Category must not exceed 100 characters");
            });
        }

        private bool BeValidUrl(string? url)
        {
            if (string.IsNullOrEmpty(url)) return true;
            return Uri.TryCreate(url, UriKind.Absolute, out var uriResult) &&
                   (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps);
        }
    }
}
