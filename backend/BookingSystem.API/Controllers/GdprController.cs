using BookingSystem.API.DTOs;
using BookingSystem.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace BookingSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class GdprController : ControllerBase
    {
        private readonly IGdprService _gdprService;
        private readonly ILogger<GdprController> _logger;

        public GdprController(IGdprService gdprService, ILogger<GdprController> logger)
        {
            _gdprService = gdprService;
            _logger = logger;
        }

        [HttpGet("my-data")]
        public async Task<ActionResult<ApiResponseDto<object>>> GetMyData()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<object>.ErrorResponse("User not authenticated"));
                }

                var consents = await _gdprService.GetUserConsentsAsync(userId);
                var processingLogs = await _gdprService.GetUserDataProcessingLogsAsync(userId, 1, 10);

                var response = new
                {
                    Consents = consents,
                    RecentProcessingLogs = processingLogs,
                    DataRights = new
                    {
                        CanRequestExport = true,
                        CanDeleteAccount = true,
                        CanWithdrawConsent = true,
                        CanViewProcessingLogs = true
                    }
                };

                await LogDataProcessing(userId, "READ", "Profile", "User viewed their GDPR data summary");

                return Ok(ApiResponseDto<object>.SuccessResponse(response));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving GDPR data");
                return BadRequest(ApiResponseDto<object>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("export-request")]
        public async Task<ActionResult<ApiResponseDto<object>>> RequestDataExport()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<object>.ErrorResponse("User not authenticated"));
                }

                var exportRequest = await _gdprService.RequestDataExportAsync(userId);

                var response = new
                {
                    RequestId = exportRequest.Id,
                    Status = exportRequest.Status,
                    RequestedAt = exportRequest.RequestedAt,
                    ExpiresAt = exportRequest.ExpiresAt,
                    Message = "Your data export request has been submitted. You will receive a notification when it's ready."
                };

                await LogDataProcessing(userId, "EXPORT_REQUEST", "Profile", "User requested data export");

                return Ok(ApiResponseDto<object>.SuccessResponse(response));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error requesting data export");
                return BadRequest(ApiResponseDto<object>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("export/{requestId}")]
        public async Task<ActionResult> DownloadDataExport(string requestId)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized();
                }

                // In a real application, you would retrieve the file from storage
                // For now, we'll generate it on-the-fly
                var exportData = await _gdprService.GenerateDataExportAsync(userId);

                await LogDataProcessing(userId, "EXPORT_DOWNLOAD", "Profile", $"User downloaded data export {requestId}");

                return File(exportData, "application/json", $"my-data-export-{DateTime.UtcNow:yyyyMMdd}.json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading data export");
                return BadRequest("Export not found or expired");
            }
        }

        [HttpPost("consent")]
        public async Task<ActionResult<ApiResponseDto<object>>> RecordConsent([FromBody] ConsentDto consentDto)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<object>.ErrorResponse("User not authenticated"));
                }

                var ipAddress = GetClientIpAddress();
                
                await _gdprService.RecordConsentAsync(userId, consentDto.ConsentType, consentDto.IsConsented, ipAddress);

                var response = new
                {
                    Message = $"Consent for {consentDto.ConsentType} has been {(consentDto.IsConsented ? "given" : "withdrawn")}",
                    ConsentType = consentDto.ConsentType,
                    IsConsented = consentDto.IsConsented,
                    RecordedAt = DateTime.UtcNow
                };

                return Ok(ApiResponseDto<object>.SuccessResponse(response));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error recording consent");
                return BadRequest(ApiResponseDto<object>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("processing-logs")]
        public async Task<ActionResult<ApiResponseDto<object>>> GetProcessingLogs([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<object>.ErrorResponse("User not authenticated"));
                }

                var logs = await _gdprService.GetUserDataProcessingLogsAsync(userId, page, pageSize);

                await LogDataProcessing(userId, "READ", "ProcessingLogs", $"User viewed processing logs (page {page})");

                return Ok(ApiResponseDto<object>.SuccessResponse(logs));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving processing logs");
                return BadRequest(ApiResponseDto<object>.ErrorResponse(ex.Message));
            }
        }

        [HttpDelete("delete-account")]
        public async Task<ActionResult<ApiResponseDto<object>>> DeleteAccount([FromBody] DeleteAccountDto deleteDto)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(ApiResponseDto<object>.ErrorResponse("User not authenticated"));
                }

                var success = await _gdprService.DeleteUserDataAsync(userId, deleteDto.Reason);

                if (success)
                {
                    var response = new
                    {
                        Message = "Your account and personal data have been successfully deleted.",
                        DeletionCompletedAt = DateTime.UtcNow,
                        Reason = deleteDto.Reason
                    };

                    return Ok(ApiResponseDto<object>.SuccessResponse(response));
                }
                else
                {
                    return BadRequest(ApiResponseDto<object>.ErrorResponse("Failed to delete account. Please contact support."));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user account");
                return BadRequest(ApiResponseDto<object>.ErrorResponse("Failed to delete account. Please contact support."));
            }
        }

        [HttpGet("privacy-policy")]
        [AllowAnonymous]
        public ActionResult<ApiResponseDto<object>> GetPrivacyPolicy()
        {
            var privacyPolicy = new
            {
                Version = "1.0",
                EffectiveDate = "2024-01-01",
                LastUpdated = "2024-01-01",
                Content = new
                {
                    DataWeCollect = new[]
                    {
                        "Personal identification information (name, email address, phone number)",
                        "Service booking information (dates, times, service preferences)",
                        "Service provider business information (business name, address, services offered)",
                        "Communication data (support tickets, emails, notifications)",
                        "Technical data (IP address, browser type, device information)",
                        "Usage data (how you interact with our service)"
                    },
                    PurposeOfProcessing = new[]
                    {
                        "To provide and manage our booking services",
                        "To process and manage service bookings",
                        "To communicate with users about their bookings and account",
                        "To improve our services and user experience",
                        "To comply with legal obligations",
                        "To prevent fraud and ensure platform security"
                    },
                    LegalBasis = new[]
                    {
                        "Contract performance - to provide the booking services you requested",
                        "Legitimate interests - to improve our services and prevent fraud",
                        "Consent - for marketing communications and analytics",
                        "Legal obligation - to comply with accounting and tax requirements"
                    },
                    DataRetention = new
                    {
                        AccountData = "Retained while your account is active and for 7 years after closure for legal compliance",
                        BookingData = "Retained for 7 years for business and legal purposes",
                        CommunicationData = "Retained for 3 years for customer service purposes",
                        TechnicalData = "Retained for 2 years for security and analytics"
                    },
                    YourRights = new[]
                    {
                        "Right to access your personal data",
                        "Right to rectify inaccurate personal data",
                        "Right to erase your personal data ('right to be forgotten')",
                        "Right to restrict processing of your personal data",
                        "Right to data portability",
                        "Right to object to processing",
                        "Right to withdraw consent at any time",
                        "Right to lodge a complaint with supervisory authority"
                    },
                    ContactInformation = new
                    {
                        DataProtectionOfficer = "dpo@bookingsystem.com",
                        SupportEmail = "privacy@bookingsystem.com",
                        Address = "BookingSystem Ltd., Data Protection Office"
                    }
                }
            };

            return Ok(ApiResponseDto<object>.SuccessResponse(privacyPolicy));
        }

        private async Task LogDataProcessing(string userId, string action, string dataType, string details)
        {
            var ipAddress = GetClientIpAddress();
            var userAgent = Request.Headers["User-Agent"].FirstOrDefault() ?? "";
            
            await _gdprService.LogDataProcessingAsync(userId, action, dataType, details, ipAddress, userAgent);
        }

        private string GetClientIpAddress()
        {
            // Check for forwarded IP addresses (when behind proxy/load balancer)
            var forwardedFor = Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(forwardedFor))
            {
                return forwardedFor.Split(',')[0].Trim();
            }

            var realIp = Request.Headers["X-Real-IP"].FirstOrDefault();
            if (!string.IsNullOrEmpty(realIp))
            {
                return realIp;
            }

            // Fall back to connection remote IP
            return HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        }
    }

    public class ConsentDto
    {
        public string ConsentType { get; set; } = string.Empty; // "DataProcessing", "Marketing", "Analytics"
        public bool IsConsented { get; set; }
    }

    public class DeleteAccountDto
    {
        public string Reason { get; set; } = string.Empty;
    }
}