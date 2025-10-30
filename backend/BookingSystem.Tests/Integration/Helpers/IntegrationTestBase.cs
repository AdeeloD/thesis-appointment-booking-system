using BookingSystem.API.Data;
using BookingSystem.API.DTOs;
using BookingSystem.Tests.Integration.Setup;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Xunit;

namespace BookingSystem.Tests.Integration.Helpers
{
    public class IntegrationTestBase : IClassFixture<CustomWebApplicationFactory>
    {
        protected readonly HttpClient Client;
        protected readonly CustomWebApplicationFactory Factory;

        public IntegrationTestBase(CustomWebApplicationFactory factory)
        {
            Factory = factory;
            Client = factory.CreateClient();
        }

   
        protected BookingSystemContext DbContext
        {
            get
            {
                var scope = Factory.Services.CreateScope();
                return scope.ServiceProvider.GetRequiredService<BookingSystemContext>();
            }
        }

      
        protected void SetAuthToken(string token)
        {
            Client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

      
        protected async Task<string> GetAuthTokenAsync(string email, string password)
        {
            var loginDto = new LoginRequestDto
            {
                Email = email,
                Password = password
            };

            var response = await Client.PostAsJsonAsync("/api/auth/login", loginDto);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<AuthResponseDto>>();
            return result!.Data.Token;
        }

      
        protected void ClearAuthToken()
        {
            Client.DefaultRequestHeaders.Authorization = null;
        }

       
        protected void CleanDatabase()
        {
            using var scope = Factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<BookingSystemContext>();

            
            context.Database.EnsureDeleted();
            context.Database.EnsureCreated();
        }
    }
}
