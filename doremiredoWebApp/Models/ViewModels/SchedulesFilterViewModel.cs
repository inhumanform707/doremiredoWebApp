namespace doremiredoWebApp.Models.ViewModels;

public class SchedulesFilterViewModel
{
    public List<Schedule> Schedules { get; set; } = new();
    public string SearchTerm { get; set; } = string.Empty;
    public string? SelectedFilter { get; set; } // "today", "week", "month", "all"
    public int TotalToday { get; set; }
    public int TotalWeek { get; set; }
    public int TotalMonth { get; set; }
    public int TotalSchedules { get; set; }
    public DateTime SelectedDate { get; set; } = DateTime.Today;
    public DateTime StartOfWeek { get; set; }
    public DateTime EndOfWeek { get; set; }
    public DateTime StartOfMonth { get; set; }
    public DateTime EndOfMonth { get; set; }
}
