using BookingSystem.API.DTOs;
using BookingSystem.API.Models;

namespace BookingSystem.API.Services
{
    public interface IAuthService
    {
        Task<AuthResponseDto> LoginAsync(LoginRequestDto loginRequest, string ipAddress, string userAgent);
        Task<AuthResponseDto> RegisterAsync(RegisterRequestDto registerRequest, string ipAddress, string userAgent);
        Task<string> GenerateJwtTokenAsync(User user);
        Task<User?> GetCurrentUserAsync(string userId);
        Task<bool> ValidateTokenAsync(string token);
    }
}