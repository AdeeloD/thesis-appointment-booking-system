using BookingSystem.API;
using BookingSystem.API.Data;
using BookingSystem.API.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace BookingSystem.Tests.Integration.Setup
{
    public class CustomWebApplicationFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Test");

            builder.ConfigureTestServices(services =>
            {
                services.AddDbContext<BookingSystemContext>(options =>
                {
                    options.UseInMemoryDatabase("InMemoryTestDb");
                    options.ConfigureWarnings(warnings =>
                        warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning));
                });

                var emailDescriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(IEmailService));
                if (emailDescriptor != null)
                {
                    services.Remove(emailDescriptor);
                }

                var mockEmailService = new Mock<IEmailService>();

                mockEmailService
                    .Setup(x => x.SendBookingConfirmationAsync(
                        It.IsAny<string>(), It.IsAny<string>(), It.IsAny<BookingEmailData>()))
                    .Returns(Task.CompletedTask);

                mockEmailService
                    .Setup(x => x.SendBookingCancellationAsync(
                        It.IsAny<string>(), It.IsAny<string>(), It.IsAny<BookingEmailData>(), It.IsAny<string>()))
                    .Returns(Task.CompletedTask);

                mockEmailService
                    .Setup(x => x.SendBookingRejectionAsync(
                        It.IsAny<string>(), It.IsAny<string>(), It.IsAny<BookingEmailData>(), It.IsAny<string>()))
                    .Returns(Task.CompletedTask);

                mockEmailService
                    .Setup(x => x.SendBookingStatusUpdateAsync(
                        It.IsAny<string>(), It.IsAny<string>(), It.IsAny<BookingEmailData>(), It.IsAny<string>()))
                    .Returns(Task.CompletedTask);

                mockEmailService
                    .Setup(x => x.SendServiceProviderNotificationAsync(
                        It.IsAny<string>(), It.IsAny<string>(), It.IsAny<BookingEmailData>(), It.IsAny<string>()))
                    .Returns(Task.CompletedTask);

                mockEmailService
                    .Setup(x => x.SendWelcomeEmailAsync(
                        It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
                    .Returns(Task.CompletedTask);

                mockEmailService
                    .Setup(x => x.SendServiceProviderApprovalAsync(
                        It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()))
                    .Returns(Task.CompletedTask);

                mockEmailService
                    .Setup(x => x.SendAdminNewProviderNotificationAsync(
                        It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
                    .Returns(Task.CompletedTask);

                services.AddScoped<IEmailService>(_ => mockEmailService.Object);
            });
        }
    }
}
