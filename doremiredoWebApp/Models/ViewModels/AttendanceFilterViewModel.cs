using doremiredoWebApp.Models;

namespace doremiredoWebApp.Models.ViewModels;

public class AttendanceFilterViewModel
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;

    // Filtered data
    public List<ScheduleStudent> ScheduleStudents { get; set; } = new();

    // Filter criteria
    public int? SelectedYear { get; set; }
    public int? SelectedMonth { get; set; }
    public string? SelectedStatus { get; set; }

    // Statistics (filtered)
    public int TotalClasses { get; set; }
    public int PresentCount { get; set; }
    public int AbsentCount { get; set; }
    public int LateCount { get; set; }
    public int ExcusedCount { get; set; }
    public int PendingCount { get; set; }
    public int AttendedCount { get; set; }
    public int AttendancePercentage { get; set; }

    // Available filters
    public List<int> AvailableYears { get; set; } = new();
    public List<int> AvailableMonths { get; set; } = new();

    // All data for stats comparison
    public int AllTimeTotalClasses { get; set; }
    public int AllTimeAttendancePercentage { get; set; }
}