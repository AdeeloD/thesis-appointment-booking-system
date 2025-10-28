using BookingSystem.API.Data;
using BookingSystem.API.DTOs;
using BookingSystem.API.Models;
using BookingSystem.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BookingSystem.API.Controllers
{
    [ApiController]
    [Route("api/team-members")]
    public class TeamMembersController : ControllerBase
    {
        private readonly BookingSystemContext _context;
        private readonly UserManager<User> _userManager;
        private readonly IEmailService _emailService;
        private readonly ILogger<TeamMembersController> _logger;

        public TeamMembersController(
            BookingSystemContext context,
            UserManager<User> userManager,
            IEmailService emailService,
            ILogger<TeamMembersController> logger)
        {
            _context = context;
            _userManager = userManager;
            _emailService = emailService;
            _logger = logger;
        }

        [HttpGet("my-team")]
        [Authorize(Roles = "ServiceProvider,Admin")]
        public async Task<ActionResult<ApiResponseDto<List<TeamMemberDto>>>> GetMyTeam()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<List<TeamMemberDto>>.ErrorResponse("User not authenticated"));
                }

                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == userId);

                if (user == null)
                {
                    return NotFound(ApiResponseDto<List<TeamMemberDto>>.ErrorResponse("User not found"));
                }

                // Load ServiceProvider based on role
                Models.ServiceProvider? serviceProvider = null;
                if (user.Role == UserRole.ServiceProvider)
                {
                    // ServiceProvider owner: Load by UserId
                    serviceProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.UserId == user.Id);
                }
                else if (user.Role == UserRole.TeamMember && !string.IsNullOrEmpty(user.ServiceProviderId))
                {
                    // TeamMember: Load by ServiceProviderId
                    serviceProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.Id == user.ServiceProviderId);
                }

                if (serviceProvider == null)
                {
                    return NotFound(ApiResponseDto<List<TeamMemberDto>>.ErrorResponse("Service provider not found"));
                }

                var teamMembers = await _context.Users
                    .Where(u => u.Role == UserRole.TeamMember && u.ServiceProviderId == serviceProvider.Id)
                    .Select(u => new TeamMemberDto
                    {
                        Id = u.Id,
                        Email = u.Email ?? "",
                        FirstName = u.FirstName,
                        LastName = u.LastName,
                        ServiceProviderId = u.ServiceProviderId ?? "",
                        ServiceProviderName = serviceProvider.BusinessName,
                        InvitedAt = u.InvitedAt,
                        JoinedAt = u.JoinedAt,
                        IsActive = u.IsActive,
                        IsInvitationAccepted = u.IsInvitationAccepted,
                        CreatedAt = u.CreatedAt,
                        UpdatedAt = u.UpdatedAt
                    })
                    .ToListAsync();

                return Ok(ApiResponseDto<List<TeamMemberDto>>.SuccessResponse(teamMembers));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<List<TeamMemberDto>>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("invite")]
        [Authorize(Roles = "ServiceProvider,Admin")]
        public async Task<ActionResult<ApiResponseDto<TeamMemberDto>>> InviteTeamMember([FromBody] InviteTeamMemberDto inviteDto)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<TeamMemberDto>.ErrorResponse("User not authenticated"));
                }

                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == userId);

                if (user == null)
                {
                    return NotFound(ApiResponseDto<TeamMemberDto>.ErrorResponse("User not found"));
                }

                // Load ServiceProvider based on role
                Models.ServiceProvider? serviceProvider = null;
                if (user.Role == UserRole.ServiceProvider)
                {
                    serviceProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.UserId == user.Id);
                }
                else if (user.Role == UserRole.TeamMember && !string.IsNullOrEmpty(user.ServiceProviderId))
                {
                    serviceProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.Id == user.ServiceProviderId);
                }

                if (serviceProvider == null)
                {
                    return NotFound(ApiResponseDto<TeamMemberDto>.ErrorResponse("Service provider not found"));
                }

                // Check if user with this email already exists
                var existingUser = await _userManager.FindByEmailAsync(inviteDto.Email);
                if (existingUser != null)
                {
                    return BadRequest(ApiResponseDto<TeamMemberDto>.ErrorResponse("User with this email already exists"));
                }

                // Create team member user
                var teamMember = new User
                {
                    UserName = inviteDto.Email,
                    Email = inviteDto.Email,
                    FirstName = inviteDto.FirstName,
                    LastName = inviteDto.LastName,
                    Role = UserRole.TeamMember,
                    ServiceProviderId = serviceProvider.Id,
                    IsActive = false, // Needs admin approval
                    EmailConfirmed = false, // Explicit false - admin jóváhagyásra vár
                    IsInvitationAccepted = false,
                    InvitedAt = DateTime.UtcNow,
                    InvitationToken = Guid.NewGuid().ToString()
                };

                // Create with a temporary random password
                var tempPassword = Guid.NewGuid().ToString() + "A1!";
                var result = await _userManager.CreateAsync(teamMember, tempPassword);

                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    return BadRequest(ApiResponseDto<TeamMemberDto>.ErrorResponse($"Failed to create team member: {errors}"));
                }

                await _userManager.AddToRoleAsync(teamMember, UserRole.TeamMember.ToString());

                // Send invitation email
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await _emailService.SendTeamMemberInvitationAsync(
                            teamMember.Email ?? "",
                            teamMember.FirstName,
                            serviceProvider.BusinessName,
                            teamMember.InvitationToken
                        );
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to send invitation email to {TeamMemberEmail}", teamMember.Email);
                    }
                });

                var dto = new TeamMemberDto
                {
                    Id = teamMember.Id,
                    Email = teamMember.Email ?? "",
                    FirstName = teamMember.FirstName,
                    LastName = teamMember.LastName,
                    ServiceProviderId = teamMember.ServiceProviderId ?? "",
                    ServiceProviderName = serviceProvider.BusinessName,
                    InvitedAt = teamMember.InvitedAt,
                    JoinedAt = teamMember.JoinedAt,
                    IsActive = teamMember.IsActive,
                    IsInvitationAccepted = teamMember.IsInvitationAccepted,
                    CreatedAt = teamMember.CreatedAt,
                    UpdatedAt = teamMember.UpdatedAt
                };

                return Ok(ApiResponseDto<TeamMemberDto>.SuccessResponse(dto, "Team member invited successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<TeamMemberDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("invitation/{token}")]
        public async Task<ActionResult<ApiResponseDto<TeamMemberDto>>> GetInvitationDetails(string token)
        {
            try
            {
                var teamMember = await _context.Users
                    .Include(u => u.ServiceProvider)
                    .FirstOrDefaultAsync(u => u.InvitationToken == token && u.Role == UserRole.TeamMember);

                if (teamMember == null)
                {
                    return NotFound(ApiResponseDto<TeamMemberDto>.ErrorResponse("Invalid invitation token"));
                }

                if (teamMember.IsInvitationAccepted)
                {
                    return BadRequest(ApiResponseDto<TeamMemberDto>.ErrorResponse("Invitation already accepted"));
                }

                var dto = new TeamMemberDto
                {
                    Id = teamMember.Id,
                    Email = teamMember.Email ?? "",
                    FirstName = teamMember.FirstName,
                    LastName = teamMember.LastName,
                    ServiceProviderId = teamMember.ServiceProviderId ?? "",
                    ServiceProviderName = teamMember.ServiceProvider?.BusinessName ?? "",
                    InvitedAt = teamMember.InvitedAt,
                    JoinedAt = teamMember.JoinedAt,
                    IsActive = teamMember.IsActive,
                    IsInvitationAccepted = teamMember.IsInvitationAccepted,
                    CreatedAt = teamMember.CreatedAt,
                    UpdatedAt = teamMember.UpdatedAt
                };

                return Ok(ApiResponseDto<TeamMemberDto>.SuccessResponse(dto));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<TeamMemberDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("accept-invitation")]
        public async Task<ActionResult<ApiResponseDto<string>>> AcceptInvitation([FromBody] AcceptTeamInvitationDto acceptDto)
        {
            try
            {
                var teamMember = await _context.Users
                    .FirstOrDefaultAsync(u => u.InvitationToken == acceptDto.Token && u.Role == UserRole.TeamMember);

                if (teamMember == null)
                {
                    return NotFound(ApiResponseDto<string>.ErrorResponse("Invalid invitation token"));
                }

                if (teamMember.IsInvitationAccepted)
                {
                    return BadRequest(ApiResponseDto<string>.ErrorResponse("Invitation already accepted"));
                }

                // Update password
                var token = await _userManager.GeneratePasswordResetTokenAsync(teamMember);
                var result = await _userManager.ResetPasswordAsync(teamMember, token, acceptDto.Password);

                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    return BadRequest(ApiResponseDto<string>.ErrorResponse($"Failed to set password: {errors}"));
                }

                // Mark invitation as accepted
                teamMember.IsInvitationAccepted = true;
                teamMember.JoinedAt = DateTime.UtcNow;
                teamMember.InvitationToken = null;
                teamMember.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return Ok(ApiResponseDto<string>.SuccessResponse("Invitation accepted. Waiting for admin approval.", "Invitation accepted successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<string>.ErrorResponse(ex.Message));
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "ServiceProvider,Admin")]
        public async Task<ActionResult<ApiResponseDto<TeamMemberDto>>> UpdateTeamMember(string id, [FromBody] InviteTeamMemberDto updateDto)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<TeamMemberDto>.ErrorResponse("User not authenticated"));
                }

                var teamMember = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == id && u.Role == UserRole.TeamMember);

                if (teamMember == null)
                {
                    return NotFound(ApiResponseDto<TeamMemberDto>.ErrorResponse("Team member not found"));
                }

                // Check if the current user is the service provider owner or admin
                var currentUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == userId);

                if (currentUser == null)
                {
                    return NotFound(ApiResponseDto<TeamMemberDto>.ErrorResponse("Current user not found"));
                }

                // Load ServiceProvider based on current user's role
                Models.ServiceProvider? currentUserProvider = null;
                if (currentUser.Role == UserRole.ServiceProvider)
                {
                    currentUserProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.UserId == currentUser.Id);
                }
                else if (currentUser.Role == UserRole.TeamMember && !string.IsNullOrEmpty(currentUser.ServiceProviderId))
                {
                    currentUserProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.Id == currentUser.ServiceProviderId);
                }

                if (currentUser.Role != UserRole.Admin && teamMember.ServiceProviderId != currentUserProvider?.Id)
                {
                    return Forbid();
                }

                // Update team member
                teamMember.FirstName = updateDto.FirstName;
                teamMember.LastName = updateDto.LastName;
                teamMember.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                // Load team member's service provider for DTO
                var teamMemberProvider = await _context.ServiceProviders
                    .FirstOrDefaultAsync(sp => sp.Id == teamMember.ServiceProviderId);

                var dto = new TeamMemberDto
                {
                    Id = teamMember.Id,
                    Email = teamMember.Email ?? "",
                    FirstName = teamMember.FirstName,
                    LastName = teamMember.LastName,
                    ServiceProviderId = teamMember.ServiceProviderId ?? "",
                    ServiceProviderName = teamMemberProvider?.BusinessName ?? "",
                    InvitedAt = teamMember.InvitedAt,
                    JoinedAt = teamMember.JoinedAt,
                    IsActive = teamMember.IsActive,
                    IsInvitationAccepted = teamMember.IsInvitationAccepted,
                    CreatedAt = teamMember.CreatedAt,
                    UpdatedAt = teamMember.UpdatedAt
                };

                return Ok(ApiResponseDto<TeamMemberDto>.SuccessResponse(dto, "Team member updated successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<TeamMemberDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "ServiceProvider,Admin")]
        public async Task<ActionResult<ApiResponseDto<string>>> DeleteTeamMember(string id)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<string>.ErrorResponse("User not authenticated"));
                }

                var teamMember = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == id && u.Role == UserRole.TeamMember);

                if (teamMember == null)
                {
                    return NotFound(ApiResponseDto<string>.ErrorResponse("Team member not found"));
                }

                // Check if the current user is the service provider owner or admin
                var currentUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == userId);

                if (currentUser == null)
                {
                    return NotFound(ApiResponseDto<string>.ErrorResponse("Current user not found"));
                }

                // Load ServiceProvider based on current user's role
                Models.ServiceProvider? currentUserProvider = null;
                if (currentUser.Role == UserRole.ServiceProvider)
                {
                    currentUserProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.UserId == currentUser.Id);
                }
                else if (currentUser.Role == UserRole.TeamMember && !string.IsNullOrEmpty(currentUser.ServiceProviderId))
                {
                    currentUserProvider = await _context.ServiceProviders
                        .FirstOrDefaultAsync(sp => sp.Id == currentUser.ServiceProviderId);
                }

                if (currentUser.Role != UserRole.Admin && teamMember.ServiceProviderId != currentUserProvider?.Id)
                {
                    return Forbid();
                }

                // Delete the team member using UserManager to properly handle Identity-related data
                var deleteResult = await _userManager.DeleteAsync(teamMember);
                if (!deleteResult.Succeeded)
                {
                    var errors = string.Join(", ", deleteResult.Errors.Select(e => e.Description));
                    return BadRequest(ApiResponseDto<string>.ErrorResponse($"Failed to delete team member: {errors}"));
                }

                return Ok(ApiResponseDto<string>.SuccessResponse("Team member deleted successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<string>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("pending-approvals")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<List<TeamMemberDto>>>> GetPendingApprovals()
        {
            try
            {
                var pendingMembers = await _context.Users
                    .Include(u => u.ServiceProvider)
                    .Where(u => u.Role == UserRole.TeamMember
                           && u.IsInvitationAccepted
                           && !u.IsActive)
                    .Select(u => new TeamMemberDto
                    {
                        Id = u.Id,
                        Email = u.Email ?? "",
                        FirstName = u.FirstName,
                        LastName = u.LastName,
                        ServiceProviderId = u.ServiceProviderId ?? "",
                        ServiceProviderName = u.ServiceProvider != null ? u.ServiceProvider.BusinessName : "",
                        InvitedAt = u.InvitedAt,
                        JoinedAt = u.JoinedAt,
                        IsActive = u.IsActive,
                        IsInvitationAccepted = u.IsInvitationAccepted,
                        CreatedAt = u.CreatedAt,
                        UpdatedAt = u.UpdatedAt
                    })
                    .ToListAsync();

                return Ok(ApiResponseDto<List<TeamMemberDto>>.SuccessResponse(pendingMembers));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<List<TeamMemberDto>>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("approved")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<List<TeamMemberDto>>>> GetApprovedTeamMembers()
        {
            try
            {
                var approvedMembers = await _context.Users
                    .Include(u => u.ServiceProvider)
                    .Where(u => u.Role == UserRole.TeamMember && u.IsActive)
                    .Select(u => new TeamMemberDto
                    {
                        Id = u.Id,
                        Email = u.Email ?? "",
                        FirstName = u.FirstName,
                        LastName = u.LastName,
                        ServiceProviderId = u.ServiceProviderId ?? "",
                        ServiceProviderName = u.ServiceProvider != null ? u.ServiceProvider.BusinessName : "",
                        InvitedAt = u.InvitedAt,
                        JoinedAt = u.JoinedAt,
                        IsActive = u.IsActive,
                        IsInvitationAccepted = u.IsInvitationAccepted,
                        CreatedAt = u.CreatedAt,
                        UpdatedAt = u.UpdatedAt
                    })
                    .ToListAsync();

                return Ok(ApiResponseDto<List<TeamMemberDto>>.SuccessResponse(approvedMembers));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<List<TeamMemberDto>>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("{id}/approve")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<TeamMemberDto>>> ApproveTeamMember(string id)
        {
            try
            {
                var teamMember = await _context.Users
                    .Include(u => u.ServiceProvider)
                    .FirstOrDefaultAsync(u => u.Id == id && u.Role == UserRole.TeamMember);

                if (teamMember == null)
                {
                    return NotFound(ApiResponseDto<TeamMemberDto>.ErrorResponse("Team member not found"));
                }

                teamMember.IsActive = true;
                teamMember.EmailConfirmed = true; // Bejelentkezés engedélyezése
                teamMember.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                // Send approval email
                if (teamMember.ServiceProvider != null)
                {
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await _emailService.SendTeamMemberApprovedAsync(
                                teamMember.Email ?? "",
                                teamMember.FirstName,
                                teamMember.ServiceProvider.BusinessName
                            );
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to send approval email to {TeamMemberEmail}", teamMember.Email);
                        }
                    });
                }

                var dto = new TeamMemberDto
                {
                    Id = teamMember.Id,
                    Email = teamMember.Email ?? "",
                    FirstName = teamMember.FirstName,
                    LastName = teamMember.LastName,
                    ServiceProviderId = teamMember.ServiceProviderId ?? "",
                    ServiceProviderName = teamMember.ServiceProvider?.BusinessName ?? "",
                    InvitedAt = teamMember.InvitedAt,
                    JoinedAt = teamMember.JoinedAt,
                    IsActive = teamMember.IsActive,
                    IsInvitationAccepted = teamMember.IsInvitationAccepted,
                    CreatedAt = teamMember.CreatedAt,
                    UpdatedAt = teamMember.UpdatedAt
                };

                return Ok(ApiResponseDto<TeamMemberDto>.SuccessResponse(dto, "Team member approved successfully"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<TeamMemberDto>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("{id}/reject")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponseDto<string>>> RejectTeamMember(string id)
        {
            try
            {
                var teamMember = await _context.Users
                    .Include(u => u.ServiceProvider)
                    .FirstOrDefaultAsync(u => u.Id == id && u.Role == UserRole.TeamMember);

                if (teamMember == null)
                {
                    return NotFound(ApiResponseDto<string>.ErrorResponse("Team member not found"));
                }

                var businessName = teamMember.ServiceProvider?.BusinessName ?? "";
                var email = teamMember.Email ?? "";
                var firstName = teamMember.FirstName;

                // Delete the team member using UserManager to properly handle Identity-related data
                var deleteResult = await _userManager.DeleteAsync(teamMember);
                if (!deleteResult.Succeeded)
                {
                    var errors = string.Join(", ", deleteResult.Errors.Select(e => e.Description));
                    return BadRequest(ApiResponseDto<string>.ErrorResponse($"Failed to delete team member: {errors}"));
                }

                // Send rejection email
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await _emailService.SendTeamMemberRejectedAsync(
                            email,
                            firstName,
                            businessName
                        );
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to send rejection email to {TeamMemberEmail}", email);
                    }
                });

                return Ok(ApiResponseDto<string>.SuccessResponse("Team member rejected and removed"));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponseDto<string>.ErrorResponse(ex.Message));
            }
        }
    }
}
