namespace doremiredoWebApp.Models.ViewModels;

public class EnrollmentsFilterViewModel
{
    public List<Enrollment> Enrollments { get; set; } = new();
    public string SearchTerm { get; set; } = string.Empty;
    public string? SelectedFilter { get; set; } // "active", "inactive", "monthly", "single", "all"
    public int TotalActive { get; set; }
    public int TotalInactive { get; set; }
    public int TotalMonthly { get; set; }
    public int TotalSingle { get; set; }
    public int TotalEnrollments { get; set; }
}
