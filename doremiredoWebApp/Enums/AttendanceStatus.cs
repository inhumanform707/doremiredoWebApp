using System.ComponentModel.DataAnnotations;

namespace doremiredoWebApp.Enums;

public enum AttendanceStatus
{
    [Display(Name = "Pending")]
    Pending = 0,

    [Display(Name = "Present")]
    Present = 1,

    [Display(Name = "Absent")]
    Absent = 2,

    [Display(Name = "Excused")]
    Excused = 3,

    [Display(Name = "Late")]
    Late = 4,

    [Display(Name = "Cancelled")]
    Cancelled = 5
}