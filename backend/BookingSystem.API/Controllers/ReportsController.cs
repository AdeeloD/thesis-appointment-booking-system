using BookingSystem.API.Data;
using BookingSystem.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Security.Claims;

namespace BookingSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "ServiceProvider,Admin,TeamMember")]
    public class ReportsController : ControllerBase
    {
        private readonly BookingSystemContext _context;

        public ReportsController(BookingSystemContext context)
        {
            _context = context;
            // Set EPPlus license context
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            // Set QuestPDF license
            QuestPDF.Settings.License = LicenseType.Community;
        }

        [HttpGet("provider/{providerId}/excel")]
        public async Task<IActionResult> ExportProviderReportToExcel(string providerId)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // Check authorization
                if (userRole != "Admin")
                {
                    // For ServiceProvider, check if they own the provider
                    // For TeamMember, check if they belong to the provider
                    var hasAccess = false;

                    if (userRole == "ServiceProvider")
                    {
                        hasAccess = await _context.ServiceProviders
                            .AnyAsync(sp => sp.Id == providerId && sp.UserId == userId);
                    }
                    else if (userRole == "TeamMember")
                    {
                        hasAccess = await _context.Users
                            .AnyAsync(u => u.Id == userId && u.ServiceProviderId == providerId);
                    }

                    if (!hasAccess)
                    {
                        return Forbid();
                    }
                }

                // Get provider data
                var provider = await _context.ServiceProviders
                    .Include(sp => sp.Owner)
                    .FirstOrDefaultAsync(sp => sp.Id == providerId);

                if (provider == null)
                {
                    return NotFound("Service provider not found");
                }

                // Get guest bookings
                var guestBookings = await _context.GuestBookings
                    .Include(gb => gb.Service)
                    .Where(gb => gb.Service.ServiceProviderId == providerId)
                    .OrderByDescending(gb => gb.AppointmentDate)
                    .ToListAsync();

                // Create Excel file
                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("Jelentés");

                // Header
                worksheet.Cells["A1"].Value = "Szolgáltató Jelentés";
                worksheet.Cells["A1:H1"].Merge = true;
                worksheet.Cells["A1"].Style.Font.Size = 16;
                worksheet.Cells["A1"].Style.Font.Bold = true;
                worksheet.Cells["A1"].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                worksheet.Cells["A2"].Value = $"Szolgáltató: {provider.BusinessName}";
                worksheet.Cells["A3"].Value = $"Létrehozva: {DateTime.Now:yyyy-MM-dd HH:mm}";

                // Statistics
                var activeGuestBookings = guestBookings.Where(b => b.Status != BookingStatus.Cancelled).ToList();
                var totalRevenue = activeGuestBookings.Sum(b => b.Service?.Price ?? 0);

                worksheet.Cells["A5"].Value = "Statisztikák";
                worksheet.Cells["A5"].Style.Font.Bold = true;
                worksheet.Cells["A6"].Value = "Összes foglalás:";
                worksheet.Cells["B6"].Value = guestBookings.Count;
                worksheet.Cells["A7"].Value = "Aktív foglalások:";
                worksheet.Cells["B7"].Value = activeGuestBookings.Count;
                worksheet.Cells["A8"].Value = "Összes bevétel:";
                worksheet.Cells["B8"].Value = totalRevenue;
                worksheet.Cells["B8"].Style.Numberformat.Format = "#,##0 Ft";

                // Bookings table
                int currentRow = 10;
                worksheet.Cells[$"A{currentRow}"].Value = "Dátum";
                worksheet.Cells[$"B{currentRow}"].Value = "Idő";
                worksheet.Cells[$"C{currentRow}"].Value = "Szolgáltatás";
                worksheet.Cells[$"D{currentRow}"].Value = "Ügyfél neve";
                worksheet.Cells[$"E{currentRow}"].Value = "Email";
                worksheet.Cells[$"F{currentRow}"].Value = "Telefon";
                worksheet.Cells[$"G{currentRow}"].Value = "Státusz";
                worksheet.Cells[$"H{currentRow}"].Value = "Ár";

                // Make header bold
                using (var range = worksheet.Cells[$"A{currentRow}:H{currentRow}"])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                }

                currentRow++;

                // Add guest bookings
                foreach (var booking in guestBookings)
                {
                    worksheet.Cells[$"A{currentRow}"].Value = booking.AppointmentDate.ToString("yyyy-MM-dd");
                    worksheet.Cells[$"B{currentRow}"].Value = $"{booking.StartTime:hh\\:mm} - {booking.EndTime:hh\\:mm}";
                    worksheet.Cells[$"C{currentRow}"].Value = booking.Service?.Name ?? "N/A";
                    worksheet.Cells[$"D{currentRow}"].Value = booking.CustomerName;
                    worksheet.Cells[$"E{currentRow}"].Value = booking.CustomerEmail;
                    worksheet.Cells[$"F{currentRow}"].Value = booking.CustomerPhone ?? "";
                    worksheet.Cells[$"G{currentRow}"].Value = booking.Status.ToString();
                    worksheet.Cells[$"H{currentRow}"].Value = booking.Service?.Price ?? 0;
                    worksheet.Cells[$"H{currentRow}"].Style.Numberformat.Format = "#,##0 Ft";
                    currentRow++;
                }

                // Auto-fit columns
                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();

                var excelData = package.GetAsByteArray();
                return File(excelData, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"Jelentés_{provider.BusinessName}_{DateTime.Now:yyyyMMdd}.xlsx");
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpGet("provider/{providerId}/pdf")]
        public async Task<IActionResult> ExportProviderReportToPdf(string providerId)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // Check authorization
                if (userRole != "Admin")
                {
                    // For ServiceProvider, check if they own the provider
                    // For TeamMember, check if they belong to the provider
                    var hasAccess = false;

                    if (userRole == "ServiceProvider")
                    {
                        hasAccess = await _context.ServiceProviders
                            .AnyAsync(sp => sp.Id == providerId && sp.UserId == userId);
                    }
                    else if (userRole == "TeamMember")
                    {
                        hasAccess = await _context.Users
                            .AnyAsync(u => u.Id == userId && u.ServiceProviderId == providerId);
                    }

                    if (!hasAccess)
                    {
                        return Forbid();
                    }
                }

                // Get provider data
                var provider = await _context.ServiceProviders
                    .Include(sp => sp.Owner)
                    .FirstOrDefaultAsync(sp => sp.Id == providerId);

                if (provider == null)
                {
                    return NotFound("Service provider not found");
                }

                // Get guest bookings
                var guestBookings = await _context.GuestBookings
                    .Include(gb => gb.Service)
                    .Where(gb => gb.Service.ServiceProviderId == providerId)
                    .OrderByDescending(gb => gb.AppointmentDate)
                    .ToListAsync();

                // Calculate statistics
                var activeGuestBookings = guestBookings.Where(b => b.Status != BookingStatus.Cancelled).ToList();
                var totalRevenue = activeGuestBookings.Sum(b => b.Service?.Price ?? 0);

                // Create PDF
                var document = Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(2, QuestPDF.Infrastructure.Unit.Centimetre);
                        page.PageColor(Colors.White);
                        page.DefaultTextStyle(x => x.FontSize(10));

                        page.Header()
                            .Text($"Szolgáltató Jelentés - {provider.BusinessName}")
                            .SemiBold().FontSize(20).FontColor(Colors.Blue.Medium);

                        page.Content()
                            .PaddingVertical(1, QuestPDF.Infrastructure.Unit.Centimetre)
                            .Column(x =>
                            {
                                x.Spacing(5);

                                x.Item().Text($"Létrehozva: {DateTime.Now:yyyy-MM-dd HH:mm}").FontSize(10);

                                x.Item().PaddingTop(10).Text("Statisztikák").SemiBold().FontSize(14);
                                x.Item().Text($"Összes foglalás: {guestBookings.Count}");
                                x.Item().Text($"Aktív foglalások: {activeGuestBookings.Count}");
                                x.Item().Text($"Összes bevétel: {totalRevenue:N0} Ft");

                                x.Item().PaddingTop(15).Text("Foglalások").SemiBold().FontSize(14);

                                // Table
                                x.Item().Table(table =>
                                {
                                    // Define columns
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.RelativeColumn(1.5f); // Dátum
                                        columns.RelativeColumn(1.5f); // Idő
                                        columns.RelativeColumn(2);    // Szolgáltatás
                                        columns.RelativeColumn(2);    // Ügyfél
                                        columns.RelativeColumn(1.5f); // Státusz
                                        columns.RelativeColumn(1);    // Ár
                                    });

                                    // Header
                                    table.Header(header =>
                                    {
                                        header.Cell().Element(CellStyle).Text("Dátum");
                                        header.Cell().Element(CellStyle).Text("Idő");
                                        header.Cell().Element(CellStyle).Text("Szolgáltatás");
                                        header.Cell().Element(CellStyle).Text("Ügyfél");
                                        header.Cell().Element(CellStyle).Text("Státusz");
                                        header.Cell().Element(CellStyle).Text("Ár");

                                        static IContainer CellStyle(IContainer container)
                                        {
                                            return container.DefaultTextStyle(x => x.SemiBold()).PaddingVertical(5).BorderBottom(1).BorderColor(Colors.Black);
                                        }
                                    });

                                    // Guest bookings
                                    foreach (var booking in guestBookings)
                                    {
                                        table.Cell().Element(CellStyle).Text(booking.AppointmentDate.ToString("yyyy-MM-dd"));
                                        table.Cell().Element(CellStyle).Text($"{booking.StartTime:hh\\:mm}-{booking.EndTime:hh\\:mm}");
                                        table.Cell().Element(CellStyle).Text(booking.Service?.Name ?? "N/A");
                                        table.Cell().Element(CellStyle).Text(booking.CustomerName);
                                        table.Cell().Element(CellStyle).Text(booking.Status.ToString());
                                        table.Cell().Element(CellStyle).Text($"{booking.Service?.Price ?? 0:N0} Ft");
                                    }

                                    static IContainer CellStyle(IContainer container)
                                    {
                                        return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5);
                                    }
                                });
                            });

                        page.Footer()
                            .AlignCenter()
                            .Text(x =>
                            {
                                x.Span("Oldal ");
                                x.CurrentPageNumber();
                            });
                    });
                });

                var pdfData = document.GeneratePdf();
                return File(pdfData, "application/pdf", $"Jelentés_{provider.BusinessName}_{DateTime.Now:yyyyMMdd}.pdf");
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
    }
}
