using doremiredoWebApp.Data;
using doremiredoWebApp.Enums;
using doremiredoWebApp.Models;
using doremiredoWebApp.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace doremiredoWebApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly DoremiredoDbContext _context;

        public HomeController(DoremiredoDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Get current month and year
            var currentDate = DateTime.Now;
            var startOfMonth = new DateTime(currentDate.Year, currentDate.Month, 1);
            var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

            var startOfYear = new DateTime(currentDate.Year, 1, 1);
            var endOfYear = new DateTime(currentDate.Year, 12, 31);

            // Calculate monthly revenue and expenses
            var monthlyRevenue = await _context.Payments
                .Where(p => p.PaymentDate >= startOfMonth && p.PaymentDate <= endOfMonth)
                .SumAsync(p => (decimal?)p.Amount) ?? 0;

            var monthlyExpenses = await _context.Expenses
                .Where(e => e.PaymentDate >= startOfMonth && e.PaymentDate <= endOfMonth)
                .SumAsync(e => (decimal?)e.Amount) ?? 0;

            // Calculate yearly revenue and expenses
            var yearlyRevenue = await _context.Payments
                .Where(p => p.PaymentDate >= startOfYear && p.PaymentDate <= endOfYear)
                .SumAsync(p => (decimal?)p.Amount) ?? 0;

            var yearlyExpenses = await _context.Expenses
                .Where(e => e.PaymentDate >= startOfYear && e.PaymentDate <= endOfYear)
                .SumAsync(e => (decimal?)e.Amount) ?? 0;

            // Calculate profits
            var monthlyProfit = monthlyRevenue - monthlyExpenses;
            var yearlyProfit = yearlyRevenue - yearlyExpenses;
            var profitMargin = monthlyRevenue > 0 ? (monthlyProfit / monthlyRevenue) * 100 : 0;

            var viewModel = new HomePageViewModel
            {
                // Statistics
                TotalActiveStudents = await _context.Students.CountAsync(s => s.Status == StudentStatus.Active),
                TotalCourses = await _context.Courses.CountAsync(c => c.IsActive),
                MonthlyRevenue = monthlyRevenue,
                MonthlyExpenses = monthlyExpenses,

                // Profit properties
                MonthlyProfit = monthlyProfit,
                ProfitMargin = profitMargin,
                YearlyRevenue = yearlyRevenue,
                YearlyExpenses = yearlyExpenses,
                YearlyProfit = yearlyProfit,

                // Other properties
                AgeGroupDistribution = await GetAgeGroupDistribution(),
                PaymentAlerts = await GetPaymentAlerts(),
                SelectedDate = DateTime.Today,
                StartOfWeek = GetStartOfWeek(DateTime.Today),
                EndOfWeek = GetEndOfWeek(DateTime.Today),

                // Initialize collections
                DailySchedules = new List<Schedule>(),
                WeeklySchedules = new List<Schedule>()
            };

            return View(viewModel);
        }

        // API endpoint for calendar events
        [HttpGet]
        public async Task<JsonResult> GetCalendarEvents(DateTime start, DateTime end)
        {
            var schedules = await _context.Schedules
                .Include(s => s.Course)
                .Include(s => s.ScheduleStudents)
                    .ThenInclude(ss => ss.Student)
                .Where(s => s.StartTime >= start && s.EndTime <= end)
                .OrderBy(s => s.StartTime)
                .ToListAsync();

            var events = schedules.Select(s => new
            {
                id = s.ScheduleId,
                // Just the student name as the title
                title = s.ScheduleStudents != null && s.ScheduleStudents.Any()
                    ? string.Join(", ", s.ScheduleStudents.Select(ss => ss.Student?.FullName ?? "Unknown"))
                    : "No students assigned",
                start = s.StartTime.ToString("yyyy-MM-ddTHH:mm:ss"),
                end = s.EndTime.ToString("yyyy-MM-ddTHH:mm:ss"),
                description = s.Description,
                location = s.Location,
                instructor = s.Instructor,
                courseName = s.Course?.CourseName,
                students = s.ScheduleStudents?.Select(ss => ss.Student?.FullName).ToList() ?? new List<string>(),
                backgroundColor = GetEventColor(s.Course?.CourseName),
                borderColor = GetEventColor(s.Course?.CourseName),
                textColor = "#ffffff",
                extendedProps = new
                {
                    description = s.Description,
                    location = s.Location,
                    instructor = s.Instructor,
                    courseName = s.Course?.CourseName,
                    students = string.Join(", ", s.ScheduleStudents?.Select(ss => ss.Student?.FullName) ?? new List<string>())
                }
            });

            return Json(events);
        }

        // API endpoint for profit trend (last 6 months)
        [HttpGet]
        public async Task<JsonResult> GetProfitTrend()
        {
            var profitData = new List<object>();

            for (int i = 5; i >= 0; i--)
            {
                var date = DateTime.Now.AddMonths(-i);
                var startOfMonth = new DateTime(date.Year, date.Month, 1);
                var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

                var revenue = await _context.Payments
                    .Where(p => p.PaymentDate >= startOfMonth && p.PaymentDate <= endOfMonth)
                    .SumAsync(p => (decimal?)p.Amount) ?? 0;

                var expenses = await _context.Expenses
                    .Where(e => e.PaymentDate >= startOfMonth && e.PaymentDate <= endOfMonth)
                    .SumAsync(e => (decimal?)e.Amount) ?? 0;

                profitData.Add(new
                {
                    month = date.ToString("MMM yyyy"),
                    revenue = revenue,
                    expenses = expenses,
                    profit = revenue - expenses
                });
            }

            return Json(profitData);
        }

        private string GetEventColor(string courseName)
        {
            // Assign different colors based on course type or just return a default
            var colors = new[] { "#007bff", "#28a745", "#dc3545", "#ffc107", "#17a2b8", "#6f42c1" };
            if (string.IsNullOrEmpty(courseName))
                return colors[0];

            var hash = courseName.GetHashCode();
            var index = Math.Abs(hash % colors.Length);
            return colors[index];
        }

        private async Task<Dictionary<string, int>> GetAgeGroupDistribution()
        {
            var students = await _context.Students.ToListAsync();
            var distribution = new Dictionary<string, int>();

            var groups = students.GroupBy(s => s.AgeGroup);
            foreach (var group in groups)
            {
                distribution[group.Key] = group.Count();
            }

            return distribution;
        }

        private async Task<List<PaymentAlert>> GetPaymentAlerts()
        {
            var alerts = new List<PaymentAlert>();

            // Get all PENDING payments (not Paid)
            var pendingPayments = await _context.Payments
                .Include(p => p.Student)
                .Include(p => p.Course)
                .Where(p => p.Status == PaymentStatus.Pending)
                .ToListAsync();

            foreach (var payment in pendingPayments)
            {
                // Check if payment is overdue
                if (payment.NextDueDate.Date < DateTime.Now.Date)
                {
                    alerts.Add(new PaymentAlert
                    {
                        PaymentId = payment.PaymentId,
                        StudentName = payment.Student?.FullName ?? "Unknown",
                        CourseName = payment.Course?.CourseName ?? "Unknown",
                        Amount = payment.Amount,
                        DueDate = payment.NextDueDate,
                        AlertType = "Overdue",
                        DaysRemaining = (payment.NextDueDate - DateTime.Now).Days
                    });
                }
                // Check if payment is due soon (within 5 days)
                else if ((payment.NextDueDate.Date - DateTime.Now.Date).Days <= 5)
                {
                    alerts.Add(new PaymentAlert
                    {
                        PaymentId = payment.PaymentId,
                        StudentName = payment.Student?.FullName ?? "Unknown",
                        CourseName = payment.Course?.CourseName ?? "Unknown",
                        Amount = payment.Amount,
                        DueDate = payment.NextDueDate,
                        AlertType = "Due Soon",
                        DaysRemaining = (payment.NextDueDate - DateTime.Now).Days
                    });
                }
            }

            return alerts.OrderBy(a => a.DueDate).ToList();
        }

        private DateTime GetStartOfWeek(DateTime date)
        {
            var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
            return date.AddDays(-diff).Date;
        }

        private DateTime GetEndOfWeek(DateTime date)
        {
            return GetStartOfWeek(date).AddDays(6);
        }
    }
}