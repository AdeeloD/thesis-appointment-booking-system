using System.Net;
using System.Net.Mail;
using System.Text;

namespace BookingSystem.API.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendBookingConfirmationAsync(string customerEmail, string customerName, BookingEmailData booking)
        {
            var subject = "Foglalás létrehozva - Megerősítésre vár";
            var body = GenerateBookingConfirmationEmail(customerName, booking);

            await SendEmailAsync(customerEmail, subject, body);
        }

        public async Task SendBookingCancellationAsync(string customerEmail, string customerName, BookingEmailData booking, string reason)
        {
            var subject = "Foglalás lemondva";
            var body = GenerateBookingCancellationEmail(customerName, booking, reason);

            await SendEmailAsync(customerEmail, subject, body);
        }

        public async Task SendBookingRejectionAsync(string customerEmail, string customerName, BookingEmailData booking, string reason)
        {
            var subject = "Foglalás elutasítva";
            var body = GenerateBookingRejectionEmail(customerName, booking, reason);

            await SendEmailAsync(customerEmail, subject, body);
        }

        public async Task SendBookingStatusUpdateAsync(string customerEmail, string customerName, BookingEmailData booking, string newStatus)
        {
            var statusText = newStatus switch
            {
                "Confirmed" => "megerősítve",
                "Completed" => "befejezve",
                "Cancelled" => "lemondva",
                _ => "frissítve"
            };

            var subject = $"Foglalás {statusText}";
            var body = GenerateBookingStatusUpdateEmail(customerName, booking, statusText);

            await SendEmailAsync(customerEmail, subject, body);
        }

        public async Task SendServiceProviderNotificationAsync(string providerEmail, string providerName, BookingEmailData booking, string action)
        {
            var actionText = action switch
            {
                "new" => "Új foglalás érkezett",
                "cancelled" => "Foglalás lemondva",
                _ => "Foglalás frissítve"
            };

            var subject = actionText;
            var body = GenerateProviderNotificationEmail(providerName, booking, action);

            await SendEmailAsync(providerEmail, subject, body);
        }

        public async Task SendServiceProviderApprovalAsync(string providerEmail, string providerName, string businessName, bool isApproved)
        {
            var subject = isApproved ? "Szolgáltató profil jóváhagyva" : "Szolgáltató profil elutasítva";
            var body = GenerateProviderApprovalEmail(providerName, businessName, isApproved);

            await SendEmailAsync(providerEmail, subject, body);
        }

        public async Task SendWelcomeEmailAsync(string email, string firstName, string role)
        {
            var subject = "Üdvözöljük a BookingSystem-ben!";
            var body = GenerateWelcomeEmail(firstName, role);

            await SendEmailAsync(email, subject, body);
        }

        private async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            try
            {
                var smtpSettings = _configuration.GetSection("EmailSettings");
                var smtpHost = smtpSettings["SmtpHost"];
                var smtpPort = smtpSettings["SmtpPort"];
                var smtpUsername = smtpSettings["SmtpUsername"];
                var smtpPassword = smtpSettings["SmtpPassword"];
                var fromEmail = smtpSettings["FromEmail"];
                var fromName = smtpSettings["FromName"];

                if (string.IsNullOrWhiteSpace(smtpHost) ||
                    string.IsNullOrWhiteSpace(smtpPort) ||
                    string.IsNullOrWhiteSpace(fromEmail))
                {
                    _logger.LogWarning(
                        "Email configuration is incomplete. Cannot send email to {Email}. " +
                        "Please configure SMTP settings in appsettings.json or environment variables.",
                        toEmail);
                    return;
                }

                if (string.IsNullOrWhiteSpace(toEmail) || !IsValidEmail(toEmail))
                {
                    _logger.LogWarning("Invalid recipient email address: {Email}", toEmail);
                    return;
                }

                var port = int.Parse(smtpPort);

                using var client = new SmtpClient(smtpHost, port);
                client.EnableSsl = bool.Parse(smtpSettings["EnableSsl"] ?? "true");

                if (!string.IsNullOrWhiteSpace(smtpUsername) && !string.IsNullOrWhiteSpace(smtpPassword))
                {
                    client.Credentials = new NetworkCredential(smtpUsername, smtpPassword);
                }

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(fromEmail, fromName ?? "BookingSystem"),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = true,
                    BodyEncoding = Encoding.UTF8
                };

                mailMessage.To.Add(toEmail);

                client.Timeout = 30000;

                await client.SendMailAsync(mailMessage);
                _logger.LogInformation("Email sent successfully to {Email} with subject '{Subject}'", toEmail, subject);
            }
            catch (SmtpException smtpEx)
            {
                _logger.LogError(smtpEx,
                    "SMTP error while sending email to {Email}. Status: {Status}. " +
                    "Please check SMTP server configuration and credentials.",
                    toEmail, smtpEx.StatusCode);
            }
            catch (FormatException formatEx)
            {
                _logger.LogError(formatEx,
                    "Invalid email address format for {Email}. Please verify the recipient email address.",
                    toEmail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Unexpected error while sending email to {Email} with subject '{Subject}'. Error: {ErrorMessage}",
                    toEmail, subject, ex.Message);
            }
        }

        private static bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }

        private string GenerateBookingConfirmationEmail(string customerName, BookingEmailData booking)
        {
            return $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>Foglalás létrehozva</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 0; padding: 20px; background-color: #f5f5f5; }}
        .container {{ max-width: 600px; margin: 0 auto; background-color: white; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
        .header {{ background-color: #4F46E5; color: white; padding: 30px; text-align: center; }}
        .content {{ padding: 30px; }}
        .booking-details {{ background-color: #F9FAFB; border-radius: 8px; padding: 20px; margin: 20px 0; }}
        .detail-row {{ display: flex; justify-content: space-between; margin-bottom: 10px; }}
        .label {{ font-weight: bold; color: #374151; }}
        .value {{ color: #6B7280; }}
        .status-badge {{ background-color: #FEF3C7; color: #92400E; padding: 4px 12px; border-radius: 12px; font-size: 14px; font-weight: 600; }}
        .footer {{ background-color: #F9FAFB; padding: 20px; text-align: center; color: #6B7280; font-size: 14px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Foglalás létrehozva!</h1>
            <p>Köszönjük a foglalását, {customerName}!</p>
        </div>
        <div class='content'>
            <p>Foglalása sikeresen létrejött a következő adatokkal:</p>
            
            <div class='booking-details'>
                <h3>Foglalási részletek</h3>
                <div class='detail-row'>
                    <span class='label'>Foglalás azonosító:</span>
                    <span class='value'>{booking.BookingId}</span>
                </div>
                <div class='detail-row'>
                    <span class='label'>Szolgáltatás:</span>
                    <span class='value'>{booking.ServiceName}</span>
                </div>
                <div class='detail-row'>
                    <span class='label'>Szolgáltató:</span>
                    <span class='value'>{booking.ServiceProviderName}</span>
                </div>
                <div class='detail-row'>
                    <span class='label'>Dátum:</span>
                    <span class='value'>{booking.AppointmentDate:yyyy. MMMM dd. (dddd)}</span>
                </div>
                <div class='detail-row'>
                    <span class='label'>Időpont:</span>
                    <span class='value'>{booking.StartTime} - {booking.EndTime}</span>
                </div>
                <div class='detail-row'>
                    <span class='label'>Időtartam:</span>
                    <span class='value'>{booking.Duration} perc</span>
                </div>
                <div class='detail-row'>
                    <span class='label'>Ár:</span>
                    <span class='value'>{booking.Price:N0} Ft</span>
                </div>
                <div class='detail-row'>
                    <span class='label'>Státusz:</span>
                    <span class='status-badge'>Megerősítésre vár</span>
                </div>
                {(string.IsNullOrEmpty(booking.Notes) ? "" : $@"
                <div class='detail-row'>
                    <span class='label'>Megjegyzések:</span>
                    <span class='value'>{booking.Notes}</span>
                </div>
                ")}
            </div>

            <h3>Szolgáltató elérhetőségek</h3>
            <div class='booking-details'>
                <div class='detail-row'>
                    <span class='label'>Cím:</span>
                    <span class='value'>{booking.ServiceProviderAddress}</span>
                </div>
                <div class='detail-row'>
                    <span class='label'>Telefon:</span>
                    <span class='value'>{booking.ServiceProviderPhone}</span>
                </div>
            </div>

            <p><strong>Fontos információk:</strong></p>
            <ul>
                <li>A foglalás megerősítésre vár. A szolgáltató hamarosan értesíti a megerősítésről.</li>
                <li>A foglalást 24 órával az időpont előtt tudja lemondani díjmentesen.</li>
                <li>Kérjük, érkezzen időben a megbeszélt helyszínre!</li>
            </ul>
        </div>
        <div class='footer'>
            <p>Köszönjük, hogy minket választott!</p>
            <p>BookingSystem Team</p>
        </div>
    </div>
</body>
</html>";
        }

        private string GenerateBookingCancellationEmail(string customerName, BookingEmailData booking, string reason)
        {
            return $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>Foglalás lemondva</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 0; padding: 20px; background-color: #f5f5f5; }}
        .container {{ max-width: 600px; margin: 0 auto; background-color: white; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
        .header {{ background-color: #DC2626; color: white; padding: 30px; text-align: center; }}
        .content {{ padding: 30px; }}
        .booking-details {{ background-color: #FEF2F2; border-radius: 8px; padding: 20px; margin: 20px 0; border-left: 4px solid #DC2626; }}
        .footer {{ background-color: #F9FAFB; padding: 20px; text-align: center; color: #6B7280; font-size: 14px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Foglalás lemondva</h1>
        </div>
        <div class='content'>
            <p>Tisztelt {customerName}!</p>
            <p>Tájékoztatjuk, hogy az alábbi foglalása lemondásra került:</p>

            <div class='booking-details'>
                <h3>Lemondott foglalás</h3>
                <p><strong>Szolgáltatás:</strong> {booking.ServiceName}</p>
                <p><strong>Dátum:</strong> {booking.AppointmentDate:yyyy. MMMM dd.} {booking.StartTime} - {booking.EndTime}</p>
                <p><strong>Szolgáltató:</strong> {booking.ServiceProviderName}</p>
                <p><strong>Lemondás oka:</strong> {reason}</p>
            </div>

            <p>Ha bármilyen kérdése van, kérjük, vegye fel velünk a kapcsolatot.</p>
        </div>
        <div class='footer'>
            <p>BookingSystem Team</p>
        </div>
    </div>
</body>
</html>";
        }

        private string GenerateBookingRejectionEmail(string customerName, BookingEmailData booking, string reason)
        {
            return $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>Foglalás elutasítva</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 0; padding: 20px; background-color: #f5f5f5; }}
        .container {{ max-width: 600px; margin: 0 auto; background-color: white; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
        .header {{ background-color: #F59E0B; color: white; padding: 30px; text-align: center; }}
        .content {{ padding: 30px; }}
        .booking-details {{ background-color: #FEF3C7; border-radius: 8px; padding: 20px; margin: 20px 0; border-left: 4px solid #F59E0B; }}
        .reason-box {{ background-color: #FFF7ED; border-radius: 8px; padding: 15px; margin: 20px 0; border-left: 4px solid #F97316; }}
        .footer {{ background-color: #F9FAFB; padding: 20px; text-align: center; color: #6B7280; font-size: 14px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Foglalás elutasítva</h1>
        </div>
        <div class='content'>
            <p>Tisztelt {customerName}!</p>
            <p>Sajnálattal értesítjük, hogy a szolgáltató elutasította az alábbi foglalását:</p>

            <div class='booking-details'>
                <h3>Elutasított foglalás</h3>
                <p><strong>Szolgáltatás:</strong> {booking.ServiceName}</p>
                <p><strong>Dátum:</strong> {booking.AppointmentDate:yyyy. MMMM dd.} {booking.StartTime} - {booking.EndTime}</p>
                <p><strong>Szolgáltató:</strong> {booking.ServiceProviderName}</p>
            </div>

            <div class='reason-box'>
                <p><strong>Elutasítás indoka:</strong></p>
                <p>{reason}</p>
            </div>

            <p>Megértését köszönjük! Kérjük, válasszon másik időpontot vagy szolgáltatást.</p>

            <p>Ha bármilyen kérdése van, kérjük, vegye fel a kapcsolatot a szolgáltatóval közvetlenül:</p>
            <p><strong>Telefon:</strong> {booking.ServiceProviderPhone}</p>
        </div>
        <div class='footer'>
            <p>BookingSystem Team</p>
        </div>
    </div>
</body>
</html>";
        }

        private string GenerateBookingStatusUpdateEmail(string customerName, BookingEmailData booking, string statusText)
        {
            var statusColor = statusText == "megerősítve" ? "#10B981" : statusText == "befejezve" ? "#3B82F6" : "#DC2626";

            return $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>Foglalás {statusText}</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 0; padding: 20px; background-color: #f5f5f5; }}
        .container {{ max-width: 600px; margin: 0 auto; background-color: white; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
        .header {{ background-color: {statusColor}; color: white; padding: 30px; text-align: center; }}
        .content {{ padding: 30px; }}
        .booking-details {{ background-color: #F9FAFB; border-radius: 8px; padding: 20px; margin: 20px 0; }}
        .footer {{ background-color: #F9FAFB; padding: 20px; text-align: center; color: #6B7280; font-size: 14px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Foglalás {statusText}!</h1>
        </div>
        <div class='content'>
            <p>Tisztelt {customerName}!</p>
            <p>Foglalása státusza frissült: <strong>{statusText}</strong></p>
            
            <div class='booking-details'>
                <h3>Foglalás részletek</h3>
                <p><strong>Szolgáltatás:</strong> {booking.ServiceName}</p>
                <p><strong>Dátum:</strong> {booking.AppointmentDate:yyyy. MMMM dd.} {booking.StartTime} - {booking.EndTime}</p>
                <p><strong>Szolgáltató:</strong> {booking.ServiceProviderName}</p>
                <p><strong>Cím:</strong> {booking.ServiceProviderAddress}</p>
            </div>
        </div>
        <div class='footer'>
            <p>BookingSystem Team</p>
        </div>
    </div>
</body>
</html>";
        }

        private string GenerateProviderNotificationEmail(string providerName, BookingEmailData booking, string action)
        {
            var actionText = action switch
            {
                "new" => "Új foglalás érkezett",
                "cancelled" => "Foglalás lemondva",
                _ => "Foglalás frissítve"
            };

            return $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>{actionText}</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 0; padding: 20px; background-color: #f5f5f5; }}
        .container {{ max-width: 600px; margin: 0 auto; background-color: white; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
        .header {{ background-color: #4F46E5; color: white; padding: 30px; text-align: center; }}
        .content {{ padding: 30px; }}
        .booking-details {{ background-color: #EEF2FF; border-radius: 8px; padding: 20px; margin: 20px 0; border-left: 4px solid #4F46E5; }}
        .footer {{ background-color: #F9FAFB; padding: 20px; text-align: center; color: #6B7280; font-size: 14px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>{actionText}</h1>
        </div>
        <div class='content'>
            <p>Tisztelt {providerName}!</p>
            
            <div class='booking-details'>
                <h3>Foglalás információk</h3>
                <p><strong>Azonosító:</strong> {booking.BookingId}</p>
                <p><strong>Szolgáltatás:</strong> {booking.ServiceName}</p>
                <p><strong>Dátum:</strong> {booking.AppointmentDate:yyyy. MMMM dd.} {booking.StartTime} - {booking.EndTime}</p>
                <p><strong>Ár:</strong> {booking.Price:N0} Ft</p>
                {(string.IsNullOrEmpty(booking.Notes) ? "" : $"<p><strong>Ügyfél megjegyzése:</strong> {booking.Notes}</p>")}
            </div>

            {(action == "new" ? "<p>Kérjük, megerősítse vagy utasítsa el a foglalást a dashboard-on keresztül.</p>" : "")}
        </div>
        <div class='footer'>
            <p>BookingSystem Team</p>
        </div>
    </div>
</body>
</html>";
        }

        private string GenerateProviderApprovalEmail(string providerName, string businessName, bool isApproved)
        {
            var headerColor = isApproved ? "#10B981" : "#DC2626";
            var statusText = isApproved ? "jóváhagyva" : "elutasítva";

            return $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>Szolgáltató profil {statusText}</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 0; padding: 20px; background-color: #f5f5f5; }}
        .container {{ max-width: 600px; margin: 0 auto; background-color: white; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
        .header {{ background-color: {headerColor}; color: white; padding: 30px; text-align: center; }}
        .content {{ padding: 30px; }}
        .footer {{ background-color: #F9FAFB; padding: 20px; text-align: center; color: #6B7280; font-size: 14px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Profil {statusText}</h1>
        </div>
        <div class='content'>
            <p>Tisztelt {providerName}!</p>
            
            {(isApproved ? $@"
            <p>Örömmel tájékoztatjuk, hogy szolgáltató profilját (<strong>{businessName}</strong>) jóváhagytuk!</p>
            <p>Mostantól:</p>
            <ul>
                <li>Létrehozhat és kezelhet szolgáltatásokat</li>
                <li>Fogadhat foglalásokat</li>
                <li>Kezelheti nyitvatartását</li>
                <li>Hozzáférhet a szolgáltató dashboard-hoz</li>
            </ul>
            <p>Kérjük, jelentkezzen be és kezdje el szolgáltatásai felvételét!</p>
            " : $@"
            <p>Sajnálattal tájékoztatjuk, hogy szolgáltató profilját (<strong>{businessName}</strong>) egyelőre nem tudtuk jóváhagyni.</p>
            <p>Kérjük, ellenőrizze és frissítse profil adatait, majd próbálkozzon újra.</p>
            <p>Ha kérdése van, kérjük, vegye fel velünk a kapcsolatot.</p>
            ")}
        </div>
        <div class='footer'>
            <p>BookingSystem Team</p>
        </div>
    </div>
</body>
</html>";
        }

        private string GenerateWelcomeEmail(string firstName, string role)
        {
            var roleText = role switch
            {
                "Customer" => "Ügyfelünk",
                "ServiceProvider" => "Szolgáltatóként",
                "Admin" => "Adminisztrátorként",
                _ => "Felhasználónk"
            };

            return $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>Üdvözöljük a BookingSystem-ben!</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 0; padding: 20px; background-color: #f5f5f5; }}
        .container {{ max-width: 600px; margin: 0 auto; background-color: white; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
        .header {{ background-color: #4F46E5; color: white; padding: 30px; text-align: center; }}
        .content {{ padding: 30px; }}
        .welcome-box {{ background-color: #EEF2FF; border-radius: 8px; padding: 20px; margin: 20px 0; text-align: center; }}
        .footer {{ background-color: #F9FAFB; padding: 20px; text-align: center; color: #6B7280; font-size: 14px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Üdvözöljük a BookingSystem-ben!</h1>
        </div>
        <div class='content'>
            <div class='welcome-box'>
                <h2>Kedves {firstName}!</h2>
                <p>Örömmel üdvözöljük {roleText} regisztráció után!</p>
            </div>
            
            {(role == "Customer" ? @"
            <p>Mint ügyfelünk, a következő lehetőségei vannak:</p>
            <ul>
                <li>Böngészhet a szolgáltatások között</li>
                <li>Időpontot foglalhat kedvenc szolgáltatóinál</li>
                <li>Kezelheti foglalásait</li>
                <li>Értékeléseket írhat</li>
            </ul>
            " : role == "ServiceProvider" ? @"
            <p>Köszönjük a regisztrációt szolgáltatóként!</p>
            <ul>
                <li>Regisztrációja sikeresen megtörtént</li>
                <li>Fiókja jelenleg adminisztrátori jóváhagyásra vár</li>
                <li>E-mail értesítést kap, amint fiókja jóváhagyásra kerül</li>
                <li>Jóváhagyás után bejelentkezhet és kezdheti el szolgáltatásai felvételét</li>
            </ul>
            <p><strong>Fontos:</strong> Addig nem tud bejelentkezni, amíg az adminisztrátor nem hagyja jóvá a fiókját.</p>
            " : @"
            <p>Mint adminisztrátor, teljes hozzáférése van a rendszerhez:</p>
            <ul>
                <li>Felhasználók kezelése</li>
                <li>Szolgáltatók jóváhagyása</li>
                <li>Rendszer monitorozása</li>
            </ul>
            ")}

            <p>Ha bármilyen kérdése van, kérjük, ne habozzon kapcsolatba lépni velünk!</p>
        </div>
        <div class='footer'>
            <p>Üdvözlettel,</p>
            <p>BookingSystem Team</p>
        </div>
    </div>
</body>
</html>";
        }

        public async Task SendTeamMemberInvitationAsync(string email, string firstName, string businessName, string invitationToken)
        {
            var subject = $"Meghívás - Csatlakozz a(z) {businessName} csapatához";
            var appUrl = _configuration["AppUrl"] ?? "http://localhost:3000";
            var invitationLink = $"{appUrl}/team/accept-invitation?token={invitationToken}";

            var body = $@"
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background-color: #DC2626; color: white; padding: 20px; text-align: center; }}
        .content {{ padding: 20px; background-color: #f9f9f9; }}
        .button {{ display: inline-block; padding: 12px 24px; background-color: #DC2626; color: white; text-decoration: none; border-radius: 5px; margin: 20px 0; }}
        .footer {{ padding: 20px; text-align: center; font-size: 12px; color: #666; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Csapat Meghívó</h1>
        </div>
        <div class='content'>
            <p>Kedves {firstName}!</p>

            <p>Meghívtak, hogy csatlakozz a(z) <strong>{businessName}</strong> csapatához munkatársként.</p>

            <p>Munkatársként a következő jogosultságaid lesznek:</p>
            <ul>
                <li>Foglalások megtekintése és kezelése</li>
                <li>Foglalások elfogadása és lemondása</li>
                <li>Foglalási jelentések exportálása</li>
            </ul>

            <p>A meghívás elfogadásához kattints az alábbi gombra:</p>

            <a href='{invitationLink}' class='button'>Meghívás Elfogadása</a>

            <p>vagy másold be ezt a linket a böngésződbe:</p>
            <p style='word-break: break-all; color: #666;'>{invitationLink}</p>

            <p><strong>Fontos:</strong> A meghívás elfogadása után az adminisztrátor jóvá kell hagyja a hozzáférésedet, mielőtt használni tudnád a fiókod.</p>
        </div>
        <div class='footer'>
            <p>Ha nem kértél ilyen meghívót, kérjük figyelmen kívül hagyni ezt az emailt.</p>
        </div>
    </div>
</body>
</html>";

            await SendEmailAsync(email, subject, body);
        }

        public async Task SendTeamMemberApprovalRequestAsync(string firstName, string lastName, string businessName)
        {
            var adminEmails = await GetAdminEmailsAsync();
            var subject = "Új munkatárs jóváhagyásra vár";
            var appUrl = _configuration["AppUrl"] ?? "http://localhost:3000";

            var body = $@"
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background-color: #DC2626; color: white; padding: 20px; text-align: center; }}
        .content {{ padding: 20px; background-color: #f9f9f9; }}
        .button {{ display: inline-block; padding: 12px 24px; background-color: #DC2626; color: white; text-decoration: none; border-radius: 5px; margin: 20px 0; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Munkatárs Jóváhagyási Kérelem</h1>
        </div>
        <div class='content'>
            <p>Új munkatárs elfogadta a meghívást és jóváhagyásra vár:</p>

            <p><strong>Név:</strong> {firstName} {lastName}</p>
            <p><strong>Szolgáltató:</strong> {businessName}</p>

            <p>Kérjük jelentkezz be az admin panelre a munkatárs jóváhagyásához.</p>

            <a href='{appUrl}/admin/team-approvals' class='button'>Admin Panel</a>
        </div>
    </div>
</body>
</html>";

            foreach (var adminEmail in adminEmails)
            {
                await SendEmailAsync(adminEmail, subject, body);
            }
        }

        public async Task SendTeamMemberApprovedAsync(string email, string firstName, string businessName)
        {
            var subject = "Hozzáférésed jóváhagyásra került";
            var appUrl = _configuration["AppUrl"] ?? "http://localhost:3000";
            var loginLink = $"{appUrl}/login";

            var body = $@"
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background-color: #DC2626; color: white; padding: 20px; text-align: center; }}
        .content {{ padding: 20px; background-color: #f9f9f9; }}
        .button {{ display: inline-block; padding: 12px 24px; background-color: #DC2626; color: white; text-decoration: none; border-radius: 5px; margin: 20px 0; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Hozzáférés Jóváhagyva</h1>
        </div>
        <div class='content'>
            <p>Kedves {firstName}!</p>

            <p>Gratulálunk! A(z) <strong>{businessName}</strong> csapatához való csatlakozásod jóváhagyásra került.</p>

            <p>Most már bejelentkezhetsz a fiókodba és hozzáférhetsz a foglalási rendszerhez.</p>

            <a href='{loginLink}' class='button'>Bejelentkezés</a>

            <p>Használd az email címedet és a meghívás elfogadásakor megadott jelszót a bejelentkezéshez.</p>
        </div>
    </div>
</body>
</html>";

            await SendEmailAsync(email, subject, body);
        }

        public async Task SendTeamMemberRejectedAsync(string email, string firstName, string businessName)
        {
            var subject = "Munkatársi kérelem elutasítva";
            var appUrl = _configuration["AppUrl"] ?? "http://localhost:3000";

            var body = $@"
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background-color: #DC2626; color: white; padding: 20px; text-align: center; }}
        .content {{ padding: 20px; background-color: #f9f9f9; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Munkatársi Kérelem Elutasítva</h1>
        </div>
        <div class='content'>
            <p>Kedves {firstName}!</p>

            <p>Sajnálattal értesítünk, hogy a(z) <strong>{businessName}</strong> csapatához való csatlakozási kérelmed elutasításra került.</p>

            <p>Ha úgy gondolod, hogy ez tévedés, kérjük, vedd fel a kapcsolatot a szolgáltatóval vagy az adminisztrátorral.</p>

            <p>Köszönjük az érdeklődésedet!</p>
        </div>
    </div>
</body>
</html>";

            await SendEmailAsync(email, subject, body);
        }

        private Task<List<string>> GetAdminEmailsAsync()
        {
            var adminEmail = _configuration["AdminEmail"];
            return Task.FromResult(adminEmail != null ? new List<string> { adminEmail } : new List<string>());
        }

        public async Task SendCustomEmailAsync(string email, string subject, string message)
        {
            await SendEmailAsync(email, subject, message);
        }

        public async Task SendAdminNewProviderNotificationAsync(string providerEmail, string providerName, string businessName)
        {
            var adminEmails = await GetAdminEmailsAsync();
            var subject = "Új szolgáltató regisztráció - Jóváhagyásra vár";
            var appUrl = _configuration["AppUrl"] ?? "http://localhost:3000";
            var approvalLink = $"{appUrl}/admin/providers";

            var body = $@"
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background-color: #DC2626; color: white; padding: 20px; text-align: center; }}
        .content {{ padding: 20px; background-color: #f9f9f9; }}
        .info-box {{ background-color: #FEF2F2; border-left: 4px solid #DC2626; padding: 15px; margin: 20px 0; }}
        .button {{ display: inline-block; padding: 12px 24px; background-color: #DC2626; color: white; text-decoration: none; border-radius: 5px; margin: 20px 0; }}
        .footer {{ padding: 20px; text-align: center; font-size: 12px; color: #666; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Új Szolgáltató Regisztráció</h1>
        </div>
        <div class='content'>
            <p>Új szolgáltató regisztrált a rendszerben és jóváhagyásra vár:</p>

            <div class='info-box'>
                <p><strong>Vállalkozás neve:</strong> {businessName}</p>
                <p><strong>Tulajdonos neve:</strong> {providerName}</p>
                <p><strong>E-mail cím:</strong> {providerEmail}</p>
            </div>

            <p>Kérjük, jelentkezz be az admin panelre a szolgáltató jóváhagyásához vagy elutasításához.</p>

            <a href='{approvalLink}' class='button'>Szolgáltatók Kezelése</a>

            <p style='word-break: break-all; color: #666; font-size: 12px;'>vagy másold be ezt a linket a böngésződbe: {approvalLink}</p>

            <p><strong>Fontos:</strong> A szolgáltató nem tud bejelentkezni, amíg nem hagyod jóvá a fiókját.</p>
        </div>
        <div class='footer'>
            <p>Ez egy automatikus értesítés az időpontfoglaló rendszerből.</p>
        </div>
    </div>
</body>
</html>";

            foreach (var adminEmail in adminEmails)
            {
                try
                {
                    await SendEmailAsync(adminEmail, subject, body);
                    _logger.LogInformation("Admin notification email sent to {AdminEmail} for new provider {ProviderEmail}", adminEmail, providerEmail);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send admin notification email to {AdminEmail} for new provider {ProviderEmail}", adminEmail, providerEmail);
                }
            }
        }
    }
}