using doremiredoWebApp.Models;
using doremiredoWebApp.Enums;

namespace doremiredoWebApp.Models.ViewModels;

public class StudentsFilterViewModel
{
    public List<Student> Students { get; set; } = new();
    public bool ShowActiveOnly { get; set; } = true;
    public string SearchTerm { get; set; } = string.Empty;
    public int TotalActive { get; set; }
    public int TotalInactive { get; set; }
    public int TotalStudents { get; set; }
}