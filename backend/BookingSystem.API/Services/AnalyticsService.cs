using BookingSystem.API.Data;
using BookingSystem.API.DTOs;
using BookingSystem.API.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace BookingSystem.API.Services
{
    public class AnalyticsService : IAnalyticsService
    {
        private readonly BookingSystemContext _context;
        private readonly ILogger<AnalyticsService> _logger;

        public AnalyticsService(BookingSystemContext context, ILogger<AnalyticsService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<BookingTrendsDto> GetBookingTrendsAsync(string serviceProviderId, DateTime? startDate, DateTime? endDate)
        {
            startDate ??= DateTime.Today.AddMonths(-3);
            endDate ??= DateTime.Today;

            var allBookingsForProvider = await _context.GuestBookings
                .Include(b => b.Service)
                .Where(b => b.Service.ServiceProviderId == serviceProviderId &&
                            b.AppointmentDate >= startDate &&
                            b.AppointmentDate <= endDate)
                .ToListAsync();

            var result = new BookingTrendsDto
            {
                ServiceProviderId = serviceProviderId,
                DailyTrends = GetDailyTrends(allBookingsForProvider),
                WeeklyTrends = GetWeeklyTrends(allBookingsForProvider),
                MonthlyTrends = GetMonthlyTrends(allBookingsForProvider),
                ServicePopularity = GetServicePopularity(allBookingsForProvider, serviceProviderId),
                PeakHours = GetPeakHours(allBookingsForProvider)
            };

            return result;
        }

        public async Task<CustomerAnalyticsDto> GetCustomerAnalyticsAsync(string serviceProviderId, DateTime? startDate, DateTime? endDate)
        {
            startDate ??= DateTime.Today.AddMonths(-3);
            endDate ??= DateTime.Today;

            var guestBookings = await _context.GuestBookings
                .Include(b => b.Service)
                .Where(b => b.Service.ServiceProviderId == serviceProviderId)
                .ToListAsync();

            var bookingsInRange = guestBookings
                .Where(b => b.AppointmentDate >= startDate && b.AppointmentDate <= endDate)
                .ToList();

            var allCustomerEmails = guestBookings.Select(b => b.CustomerEmail).Distinct().ToList();
            var totalCustomers = allCustomerEmails.Count;

            var newCustomersThisMonth = guestBookings
                .Where(b => b.CreatedAt >= DateTime.Today.AddMonths(-1))
                .Select(b => b.CustomerEmail)
                .Distinct()
                .Count();

            var returningCustomers = guestBookings
                .GroupBy(b => b.CustomerEmail)
                .Count(g => g.Count() > 1);

            var result = new CustomerAnalyticsDto
            {
                ServiceProviderId = serviceProviderId,
                TotalCustomers = totalCustomers,
                NewCustomersThisMonth = newCustomersThisMonth,
                ReturningCustomers = returningCustomers,
                CustomerRetentionRate = totalCustomers > 0 ? (decimal)returningCustomers / totalCustomers * 100 : 0,
                TopCustomers = GetTopGuestCustomers(guestBookings),
                CustomerSegments = GetCustomerSegments(guestBookings),
                CustomerBehavior = GetCustomerBehavior(guestBookings)
            };

            return result;
        }

        private List<DailyBookingTrendDto> GetDailyTrends(List<GuestBooking> guestBookings)
        {
            var dailyData = new List<DailyBookingTrendDto>();

            var allDates = guestBookings.Select(b => b.AppointmentDate)
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            foreach (var date in allDates)
            {
                var guestOnDate = guestBookings.Where(b => b.AppointmentDate == date).ToList();

                dailyData.Add(new DailyBookingTrendDto
                {
                    Date = date,
                    TotalBookings = guestOnDate.Count,
                    ConfirmedBookings = guestOnDate.Count(b => b.Status == BookingStatus.Confirmed),
                    CancelledBookings = guestOnDate.Count(b => b.Status == BookingStatus.Cancelled),
                    TotalRevenue = guestOnDate.Where(b => b.Status != BookingStatus.Cancelled).Sum(b => b.Service?.Price ?? 0)
                });
            }

            return dailyData;
        }

        private List<WeeklyBookingTrendDto> GetWeeklyTrends(List<GuestBooking> guestBookings)
        {
            var calendar = CultureInfo.CurrentCulture.Calendar;
            var weeklyData = new Dictionary<(int Year, int Week), WeeklyBookingTrendDto>();

            var allBookings = guestBookings.Select(b => new { b.AppointmentDate, b.Status, Price = b.Service?.Price ?? 0 })
                .ToList();

            foreach (var booking in allBookings)
            {
                var year = booking.AppointmentDate.Year;
                var week = calendar.GetWeekOfYear(booking.AppointmentDate, CalendarWeekRule.FirstDay, DayOfWeek.Monday);
                var key = (year, week);

                if (!weeklyData.ContainsKey(key))
                {
                    weeklyData[key] = new WeeklyBookingTrendDto
                    {
                        Year = year,
                        Week = week,
                        WeekStartDate = GetWeekStart(booking.AppointmentDate),
                        TotalBookings = 0,
                        ConfirmedBookings = 0,
                        TotalRevenue = 0
                    };
                }

                weeklyData[key].TotalBookings++;
                if (booking.Status == BookingStatus.Confirmed)
                {
                    weeklyData[key].ConfirmedBookings++;
                    weeklyData[key].TotalRevenue += booking.Price;
                }
            }

            foreach (var trend in weeklyData.Values)
            {
                trend.AverageBookingsPerDay = Math.Round((decimal)trend.TotalBookings / 7, 2);
            }

            return weeklyData.Values.OrderBy(w => w.Year).ThenBy(w => w.Week).ToList();
        }

        private List<MonthlyBookingTrendDto> GetMonthlyTrends(List<GuestBooking> guestBookings)
        {
            var monthlyData = new Dictionary<(int Year, int Month), MonthlyBookingTrendDto>();

            var allBookings = guestBookings.Select(b => new { b.AppointmentDate, b.Status, Price = b.Service?.Price ?? 0 })
                .ToList();

            foreach (var booking in allBookings)
            {
                var year = booking.AppointmentDate.Year;
                var month = booking.AppointmentDate.Month;
                var key = (year, month);

                if (!monthlyData.ContainsKey(key))
                {
                    monthlyData[key] = new MonthlyBookingTrendDto
                    {
                        Year = year,
                        Month = month,
                        MonthName = new DateTime(year, month, 1).ToString("MMMM", CultureInfo.CurrentCulture),
                        TotalBookings = 0,
                        ConfirmedBookings = 0,
                        TotalRevenue = 0
                    };
                }

                monthlyData[key].TotalBookings++;
                if (booking.Status == BookingStatus.Confirmed)
                {
                    monthlyData[key].ConfirmedBookings++;
                    monthlyData[key].TotalRevenue += booking.Price;
                }
            }

            var sortedMonths = monthlyData.Values.OrderBy(m => m.Year).ThenBy(m => m.Month).ToList();
            for (int i = 1; i < sortedMonths.Count; i++)
            {
                var current = sortedMonths[i];
                var previous = sortedMonths[i - 1];

                if (previous.TotalBookings > 0)
                {
                    current.GrowthPercentage = Math.Round(
                        ((decimal)(current.TotalBookings - previous.TotalBookings) / previous.TotalBookings) * 100, 2);
                }
            }

            return sortedMonths;
        }

        private List<ServicePopularityDto> GetServicePopularity(List<GuestBooking> bookings, string serviceProviderId)
        {
            var services = bookings.Select(b => b.Service).Distinct();

            var popularity = services.Select(service =>
            {
                var serviceBookings = bookings.Where(b => b.ServiceId == service.Id).ToList();
                var totalBookings = serviceBookings.Count;
                var cancellations = serviceBookings.Count(b => b.Status == BookingStatus.Cancelled);
                var revenue = serviceBookings.Count(b => b.Status != BookingStatus.Cancelled) * service.Price;

                return new ServicePopularityDto
                {
                    ServiceId = service.Id,
                    ServiceName = service.Name,
                    TotalBookings = totalBookings,
                    TotalRevenue = revenue,
                    CancellationCount = cancellations,
                    CancellationRate = totalBookings > 0 ? Math.Round((double)cancellations / totalBookings * 100, 2) : 0
                };
            }).ToList();

            return popularity.OrderByDescending(p => p.TotalBookings).ToList();
        }

        private PeakHoursDto GetPeakHours(List<GuestBooking> guestBookings)
        {
            var hourlyDistribution = new Dictionary<int, int>();

            for (int hour = 0; hour < 24; hour++)
            {
                hourlyDistribution[hour] = 0;
            }

            foreach (var booking in guestBookings)
            {
                var hour = booking.StartTime.Hours;
                hourlyDistribution[hour]++;
            }

            var sortedHours = hourlyDistribution.OrderByDescending(h => h.Value).ToList();

            return new PeakHoursDto
            {
                HourlyDistribution = hourlyDistribution.Select(h => new HourlyBookingDto
                {
                    Hour = h.Key,
                    BookingCount = h.Value
                }).OrderBy(h => h.Hour).ToList(),
                BusiestHours = sortedHours.Take(3).Select(h => $"{h.Key:D2}:00").ToList(),
                QuietestHours = sortedHours.TakeLast(3).Select(h => $"{h.Key:D2}:00").ToList()
            };
        }

        private List<TopCustomerDto> GetTopGuestCustomers(List<GuestBooking> bookings)
        {
            var customerGroups = bookings
                .GroupBy(b => b.CustomerEmail)
                .Select(g => new
                {
                    CustomerEmail = g.Key,
                    Bookings = g.ToList()
                })
                .OrderByDescending(g => g.Bookings.Count)
                .Take(10)
                .ToList();

            var topCustomers = new List<TopCustomerDto>();

            foreach (var group in customerGroups)
            {
                var favoriteServices = group.Bookings
                    .GroupBy(b => b.Service?.Name)
                    .OrderByDescending(g => g.Count())
                    .Take(3)
                    .Select(g => g.Key ?? "N/A")
                    .ToList();

                var firstBooking = group.Bookings.First();

                topCustomers.Add(new TopCustomerDto
                {
                    CustomerId = group.CustomerEmail,
                    CustomerName = firstBooking.CustomerName,
                    CustomerEmail = group.CustomerEmail,
                    TotalBookings = group.Bookings.Count,
                    TotalSpent = group.Bookings.Where(b => b.Status != BookingStatus.Cancelled).Sum(b => b.Service?.Price ?? 0),
                    LastBookingDate = group.Bookings.Max(b => b.AppointmentDate),
                    FirstBookingDate = group.Bookings.Min(b => b.AppointmentDate),
                    FavoriteServices = favoriteServices
                });
            }

            return topCustomers;
        }

        private List<CustomerSegmentDto> GetCustomerSegments(List<GuestBooking> bookings)
        {
            var customerSpending = bookings
                .Where(b => b.Status != BookingStatus.Cancelled)
                .GroupBy(b => b.CustomerEmail)
                .Select(g => new
                {
                    CustomerEmail = g.Key,
                    TotalSpent = g.Sum(b => b.Service?.Price ?? 0),
                    BookingCount = g.Count()
                })
                .ToList();

            var totalCustomers = customerSpending.Count;
            if (totalCustomers == 0) return new List<CustomerSegmentDto>();

            var segments = new List<CustomerSegmentDto>
            {
                new CustomerSegmentDto
                {
                    SegmentName = "VIP (5+ foglalás)",
                    CustomerCount = customerSpending.Count(c => c.BookingCount >= 5),
                    AverageSpending = customerSpending.Where(c => c.BookingCount >= 5).Any()
                        ? customerSpending.Where(c => c.BookingCount >= 5).Average(c => c.TotalSpent)
                        : 0,
                    Percentage = Math.Round((double)customerSpending.Count(c => c.BookingCount >= 5) / totalCustomers * 100, 2)
                },
                new CustomerSegmentDto
                {
                    SegmentName = "Rendszeres (2-4 foglalás)",
                    CustomerCount = customerSpending.Count(c => c.BookingCount >= 2 && c.BookingCount < 5),
                    AverageSpending = customerSpending.Where(c => c.BookingCount >= 2 && c.BookingCount < 5).Any()
                        ? customerSpending.Where(c => c.BookingCount >= 2 && c.BookingCount < 5).Average(c => c.TotalSpent)
                        : 0,
                    Percentage = Math.Round((double)customerSpending.Count(c => c.BookingCount >= 2 && c.BookingCount < 5) / totalCustomers * 100, 2)
                },
                new CustomerSegmentDto
                {
                    SegmentName = "Új (1 foglalás)",
                    CustomerCount = customerSpending.Count(c => c.BookingCount == 1),
                    AverageSpending = customerSpending.Where(c => c.BookingCount == 1).Any()
                        ? customerSpending.Where(c => c.BookingCount == 1).Average(c => c.TotalSpent)
                        : 0,
                    Percentage = Math.Round((double)customerSpending.Count(c => c.BookingCount == 1) / totalCustomers * 100, 2)
                }
            };

            return segments;
        }

        private CustomerBehaviorDto GetCustomerBehavior(List<GuestBooking> bookings)
        {
            var customerBookings = bookings
                .GroupBy(b => b.CustomerEmail)
                .Select(g => new
                {
                    CustomerEmail = g.Key,
                    Bookings = g.OrderBy(b => b.AppointmentDate).ToList()
                })
                .ToList();

            var totalCustomers = customerBookings.Count;
            var totalBookings = bookings.Count;

            var preferredDays = bookings
                .GroupBy(b => b.AppointmentDate.DayOfWeek.ToString())
                .ToDictionary(g => g.Key, g => g.Count());

            var preferredTimeSlots = new Dictionary<string, int>
            {
                ["Reggel (06:00-10:00)"] = bookings.Count(b => b.StartTime.Hours >= 6 && b.StartTime.Hours < 10),
                ["Délelőtt (10:00-12:00)"] = bookings.Count(b => b.StartTime.Hours >= 10 && b.StartTime.Hours < 12),
                ["Délután (12:00-17:00)"] = bookings.Count(b => b.StartTime.Hours >= 12 && b.StartTime.Hours < 17),
                ["Este (17:00-21:00)"] = bookings.Count(b => b.StartTime.Hours >= 17 && b.StartTime.Hours < 21)
            };

            double avgDaysBetweenBookings = 0;
            int countWithMultipleBookings = 0;

            foreach (var customer in customerBookings.Where(c => c.Bookings.Count > 1))
            {
                for (int i = 1; i < customer.Bookings.Count; i++)
                {
                    var daysBetween = (customer.Bookings[i].AppointmentDate - customer.Bookings[i - 1].AppointmentDate).TotalDays;
                    avgDaysBetweenBookings += daysBetween;
                    countWithMultipleBookings++;
                }
            }

            if (countWithMultipleBookings > 0)
            {
                avgDaysBetweenBookings /= countWithMultipleBookings;
            }

            return new CustomerBehaviorDto
            {
                AverageBookingsPerCustomer = totalCustomers > 0 ? Math.Round((double)totalBookings / totalCustomers, 2) : 0,
                AverageTimeBetweenBookings = Math.Round(avgDaysBetweenBookings, 1),
                PreferredDays = preferredDays,
                PreferredTimeSlots = preferredTimeSlots,
                CancellationRate = totalBookings > 0
                    ? Math.Round((double)bookings.Count(b => b.Status == BookingStatus.Cancelled) / totalBookings * 100, 2)
                    : 0
            };
        }

        private DateTime GetWeekStart(DateTime date)
        {
            var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
            return date.AddDays(-1 * diff).Date;
        }
    }
}