using AutoMapper;
using BookingSystem.API.Data;
using BookingSystem.API.DTOs;
using BookingSystem.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace BookingSystem.API.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly IConfiguration _configuration;
        private readonly IMapper _mapper;
        private readonly BookingSystemContext _context;
        private readonly IEmailService _emailService;
        private readonly IGdprService _gdprService;
        private readonly ILogger<AuthService> _logger;

        public AuthService(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            IConfiguration configuration,
            IMapper mapper,
            BookingSystemContext context,
            IEmailService emailService,
            IGdprService gdprService,
            ILogger<AuthService> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _configuration = configuration;
            _mapper = mapper;
            _context = context;
            _emailService = emailService;
            _gdprService = gdprService;
            _logger = logger;
        }

        public async Task<AuthResponseDto> LoginAsync(LoginRequestDto loginRequest, string ipAddress, string userAgent)
        {
            var user = await _userManager.FindByEmailAsync(loginRequest.Email);
            if (user == null)
            {
                throw new UnauthorizedAccessException("Hibás e-mail cím");
            }

            if (!user.IsActive)
            {
                throw new UnauthorizedAccessException("A fiók inaktív");
            }

            // ServiceProvider jóváhagyás ellenőrzése
            if (user.Role == UserRole.ServiceProvider)
            {
                var serviceProvider = await _context.ServiceProviders
                    .FirstOrDefaultAsync(sp => sp.UserId == user.Id);

                if (serviceProvider == null || !serviceProvider.IsApproved)
                {
                    throw new UnauthorizedAccessException("A fiókja még nincs jóváhagyva. Kérjük várjon az adminisztrátor jóváhagyására.");
                }
            }

            // TeamMember jóváhagyás ellenőrzése
            if (user.Role == UserRole.TeamMember)
            {
                if (!user.IsInvitationAccepted)
                {
                    throw new UnauthorizedAccessException("A meghívást még nem fogadta el.");
                }

                if (!user.IsActive)
                {
                    throw new UnauthorizedAccessException("A fiókja még nincs jóváhagyva. Kérjük várjon az adminisztrátor jóváhagyására.");
                }
            }

            var result = await _signInManager.CheckPasswordSignInAsync(user, loginRequest.Password, false);
            if (!result.Succeeded)
            {
                throw new UnauthorizedAccessException("Hibás jelszó");
            }

            var token = await GenerateJwtTokenAsync(user);

            // Log successful login with IP and User Agent
            _ = Task.Run(async () =>
            {
                try
                {
                    await _gdprService.LogDataProcessingAsync(
                        user.Id,
                        "LOGIN",
                        "Authentication",
                        $"User logged in successfully with email: {user.Email}",
                        ipAddress,
                        userAgent
                    );
                }
                catch (Exception ex)
                {
                    // Don't fail login if logging fails
                    _logger.LogWarning(ex, "Failed to log GDPR login for user {UserId}", user.Id);
                }
            });

            // Load ServiceProvider data based on role
            Models.ServiceProvider? serviceProviderData = null;

            if (user.Role == UserRole.ServiceProvider)
            {
                // For ServiceProvider owners: Load by UserId (they OWN the ServiceProvider)
                serviceProviderData = await _context.ServiceProviders
                    .Include(sp => sp.Owner)
                    .FirstOrDefaultAsync(sp => sp.UserId == user.Id);
            }
            else if (user.Role == UserRole.TeamMember && !string.IsNullOrEmpty(user.ServiceProviderId))
            {
                // For TeamMembers: Load by ServiceProviderId (they BELONG to a ServiceProvider)
                serviceProviderData = await _context.ServiceProviders
                    .Include(sp => sp.Owner)
                    .Include(sp => sp.Services)
                    .Include(sp => sp.WorkingHours)
                    .FirstOrDefaultAsync(sp => sp.Id == user.ServiceProviderId);
            }

            ServiceProviderDto? serviceProviderDto = null;
            if (serviceProviderData != null)
            {
                serviceProviderDto = _mapper.Map<ServiceProviderDto>(serviceProviderData);
            }

            var userDto = new UserDto
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Role = user.Role,
                IsActive = user.IsActive,
                IsApproved = serviceProviderData?.IsApproved,
                ServiceProvider = serviceProviderDto,
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt
            };

            return new AuthResponseDto
            {
                Token = token,
                User = userDto,
                ExpiresAt = DateTime.UtcNow.AddHours(24)
            };
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterRequestDto registerRequest, string ipAddress, string userAgent)
        {
            var existingUser = await _userManager.FindByEmailAsync(registerRequest.Email);
            if (existingUser != null)
            {
                throw new InvalidOperationException("User with this email already exists");
            }

            User? user = null;
            Models.ServiceProvider? serviceProvider = null;

            // Use transaction for ServiceProvider registration to ensure atomicity
            if (registerRequest.Role == UserRole.ServiceProvider)
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // Create user
                    user = new User
                    {
                        UserName = registerRequest.Email,
                        Email = registerRequest.Email,
                        FirstName = registerRequest.FirstName,
                        LastName = registerRequest.LastName,
                        Role = registerRequest.Role,
                        IsActive = true,
                        EmailConfirmed = false // ServiceProviders wait for admin approval
                    };

                    var result = await _userManager.CreateAsync(user, registerRequest.Password);
                    if (!result.Succeeded)
                    {
                        var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                        throw new InvalidOperationException($"Failed to create user: {errors}");
                    }

                    await _userManager.AddToRoleAsync(user, registerRequest.Role.ToString());

                    // Validate ServiceProvider fields
                    if (string.IsNullOrWhiteSpace(registerRequest.CompanyName))
                    {
                        throw new InvalidOperationException("Company name is required for service providers");
                    }
                    if (string.IsNullOrWhiteSpace(registerRequest.CompanyCity))
                    {
                        throw new InvalidOperationException("Company city is required for service providers");
                    }
                    if (string.IsNullOrWhiteSpace(registerRequest.CompanyAddress))
                    {
                        throw new InvalidOperationException("Company address is required for service providers");
                    }
                    if (string.IsNullOrWhiteSpace(registerRequest.CompanyPhone))
                    {
                        throw new InvalidOperationException("Company phone is required for service providers");
                    }
                    if (string.IsNullOrWhiteSpace(registerRequest.CompanyCategory))
                    {
                        throw new InvalidOperationException("Company category is required for service providers");
                    }
                    if (string.IsNullOrWhiteSpace(registerRequest.TaxNumber))
                    {
                        throw new InvalidOperationException("Tax number is required for service providers");
                    }
                    if (string.IsNullOrWhiteSpace(registerRequest.LegalForm))
                    {
                        throw new InvalidOperationException("Legal form is required for service providers");
                    }

                    // Create ServiceProvider profile
                    serviceProvider = new Models.ServiceProvider
                    {
                        UserId = user.Id,
                        BusinessName = registerRequest.CompanyName,
                        Description = "Szolgáltatás leírása - kérjük frissítse!",
                        City = registerRequest.CompanyCity,
                        Address = registerRequest.CompanyAddress,
                        Phone = registerRequest.CompanyPhone,
                        Category = registerRequest.CompanyCategory,
                        TaxNumber = registerRequest.TaxNumber,
                        LegalForm = registerRequest.LegalForm,
                        IsApproved = false // Waiting for admin approval
                    };

                    _context.ServiceProviders.Add(serviceProvider);
                    await _context.SaveChangesAsync();

                    // Commit transaction
                    await transaction.CommitAsync();

                    _logger.LogInformation("ServiceProvider created successfully for user {UserEmail} with ID {ServiceProviderId}", user.Email, serviceProvider.Id);
                }
                catch (Exception ex)
                {
                    // Rollback transaction on any error
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Failed to create ServiceProvider for user {UserEmail}", registerRequest.Email);

                    // Clean up user if it was created
                    if (user != null)
                    {
                        try
                        {
                            await _userManager.DeleteAsync(user);
                        }
                        catch (Exception deleteEx)
                        {
                            _logger.LogError(deleteEx, "Failed to clean up user after ServiceProvider creation failure");
                        }
                    }

                    throw new InvalidOperationException($"Failed to create service provider account: {ex.Message}", ex);
                }
            }
            else
            {
                // For non-ServiceProvider roles, simple user creation
                user = new User
                {
                    UserName = registerRequest.Email,
                    Email = registerRequest.Email,
                    FirstName = registerRequest.FirstName,
                    LastName = registerRequest.LastName,
                    Role = registerRequest.Role,
                    IsActive = true,
                    EmailConfirmed = registerRequest.Role == UserRole.Admin
                };

                var result = await _userManager.CreateAsync(user, registerRequest.Password);
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Failed to create user: {errors}");
                }

                await _userManager.AddToRoleAsync(user, registerRequest.Role.ToString());
            }

            // Log user registration and record initial consent with IP and User Agent
            _ = Task.Run(async () =>
            {
                try
                {
                    await _gdprService.LogDataProcessingAsync(
                        user.Id,
                        "CREATE",
                        "Profile",
                        $"User account created with role: {registerRequest.Role}",
                        ipAddress,
                        userAgent
                    );

                    // Record initial consent for data processing (GDPR compliance)
                    await _gdprService.RecordConsentAsync(
                        user.Id,
                        "DataProcessing",
                        true, // User implicitly consents by registering
                        ipAddress
                    );
                }
                catch (Exception ex)
                {
                    // Don't fail registration if logging fails
                    _logger.LogWarning(ex, "Failed to log GDPR registration for user {UserId}", user.Id);
                }
            });

            // Send welcome email synchronously for critical notification
            try
            {
                await _emailService.SendWelcomeEmailAsync(
                    user.Email ?? "",
                    user.FirstName,
                    registerRequest.Role.ToString()
                );
            }
            catch (Exception emailEx)
            {
                // Log but don't fail registration if email fails
                _logger.LogWarning(emailEx, "Failed to send welcome email to {UserEmail}", user.Email);
            }

            // Send admin notification for new service provider registration
            if (registerRequest.Role == UserRole.ServiceProvider && serviceProvider != null)
            {
                try
                {
                    await _emailService.SendAdminNewProviderNotificationAsync(
                        user.Email ?? "",
                        $"{user.FirstName} {user.LastName}",
                        serviceProvider.BusinessName
                    );
                }
                catch (Exception adminEmailEx)
                {
                    // Log but don't fail registration if admin notification fails
                    _logger.LogWarning(adminEmailEx, "Failed to send admin notification for new provider {UserEmail}", user.Email);
                }
            }

            // For ServiceProvider, DO NOT generate token - they must wait for admin approval
            if (registerRequest.Role == UserRole.ServiceProvider)
            {
                var userDto = new UserDto
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Role = user.Role,
                    IsActive = user.IsActive,
                    IsApproved = false, // Not approved yet
                    CreatedAt = user.CreatedAt,
                    UpdatedAt = user.UpdatedAt
                };

                // Return response WITHOUT token - user cannot login yet
                return new AuthResponseDto
                {
                    Token = string.Empty, // No token for unapproved service providers
                    User = userDto,
                    ExpiresAt = DateTime.UtcNow
                };
            }

            // For other roles (Admin, Customer), generate token and allow login
            var token = await GenerateJwtTokenAsync(user);

            var approvedUserDto = new UserDto
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Role = user.Role,
                IsActive = user.IsActive,
                IsApproved = null, // Only relevant for ServiceProvider
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt
            };

            return new AuthResponseDto
            {
                Token = token,
                User = approvedUserDto,
                ExpiresAt = DateTime.UtcNow.AddHours(24)
            };
        }

        public async Task<string> GenerateJwtTokenAsync(User user)
        {
            var jwtSettings = _configuration.GetSection("JWT");
            var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey is not configured");
            var issuer = jwtSettings["Issuer"] ?? throw new InvalidOperationException("JWT Issuer is not configured");
            var audience = jwtSettings["Audience"] ?? throw new InvalidOperationException("JWT Audience is not configured");

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id),
                new(ClaimTypes.Email, user.Email ?? string.Empty),
                new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
                new(ClaimTypes.Role, user.Role.ToString()),
                new("firstName", user.FirstName),
                new("lastName", user.LastName)
            };

            // If TeamMember, add ServiceProviderId to claims
            if (user.Role == UserRole.TeamMember && !string.IsNullOrEmpty(user.ServiceProviderId))
            {
                claims.Add(new Claim("serviceProviderId", user.ServiceProviderId));
            }

            var roles = await _userManager.GetRolesAsync(user);
            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.UtcNow.AddHours(24),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public async Task<User?> GetCurrentUserAsync(string userId)
        {
            return await _context.Users
                .Include(u => u.ServiceProvider)
                .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive);
        }

        public Task<bool> ValidateTokenAsync(string token)
        {
            try
            {
                var jwtSettings = _configuration.GetSection("JWT");
                var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey is not configured");

                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.ASCII.GetBytes(secretKey);

                tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings["Issuer"],
                    ValidateAudience = true,
                    ValidAudience = jwtSettings["Audience"],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                }, out SecurityToken validatedToken);

                return Task.FromResult(true);
            }
            catch
            {
                return Task.FromResult(false);
            }
        }
    }
}