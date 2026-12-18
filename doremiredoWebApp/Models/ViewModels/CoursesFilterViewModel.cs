using doremiredoWebApp.Enums;

namespace doremiredoWebApp.Models.ViewModels;

public class CoursesFilterViewModel
{
    public List<Course> Courses { get; set; } = new();
    public string? SelectedFilter { get; set; } // "enrolled", "monthly", "single", "inactive", or "all"
    public string SearchTerm { get; set; } = string.Empty;
    public int TotalEnrolled { get; set; }
    public int TotalMonthly { get; set; }
    public int TotalSingle { get; set; }
    public int TotalInactive { get; set; }
    public int TotalCourses { get; set; }
}
