// HomePageViewModel.cs
using System;
using System.Collections.Generic;

namespace doremiredoWebApp.Models.ViewModels;

public class HomePageViewModel
{
    public DateTime SelectedDate { get; set; }
    public DateTime StartOfWeek { get; set; }
    public DateTime EndOfWeek { get; set; }
    public List<Schedule> DailySchedules { get; set; }
    public List<Schedule> WeeklySchedules { get; set; }

    // Statistics for dashboard
    public Dictionary<string, int> AgeGroupDistribution { get; set; }
    public List<PaymentAlert> PaymentAlerts { get; set; }
    public int TotalActiveStudents { get; set; }
    public int TotalCourses { get; set; }
    public decimal MonthlyRevenue { get; set; }
    public decimal MonthlyExpenses { get; set; }

    // Profit calculation
    public decimal MonthlyProfit { get; set; }
    public decimal ProfitMargin { get; set; } // Percentage
    public decimal YearlyRevenue { get; set; }
    public decimal YearlyExpenses { get; set; }
    public decimal YearlyProfit { get; set; }
}