using doremiredoWebApp.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace doremiredoWebApp.Models;

public class Schedule
{
    [Key]
    public int ScheduleId { get; set; }


    [Required]
    public int CourseId { get; set; }


    [Required]
    [StringLength(200)]
    [Display(Name = "Lecture Title")]
    public string Title { get; set; } = string.Empty;


    [Required]
    [DataType(DataType.DateTime)]
    [Display(Name = "Start Time")]
    public DateTime StartTime { get; set; }


    [Required]
    [DataType(DataType.DateTime)]
    [Display(Name = "End Time")]
    public DateTime EndTime { get; set; }


    [StringLength(255)]
    public string Location { get; set; } = "doremiredo";


    [StringLength(500)]
    public string? Description { get; set; }


    [StringLength(100)]
    public string Instructor { get; set; } = "Lovorka Ivankovic Jakelic";


    [Display(Name = "Is Recurring")]
    public bool IsRecurring { get; set; } = false;


    [Display(Name = "Recurrence Pattern")]
    [StringLength(50)]
    public string? RecurrencePattern { get; set; } // "Weekly", "Bi-weekly", "Monthly"


    // Track when the last occurrence was generated
    [Display(Name = "Last Generated")]
    [DataType(DataType.DateTime)]
    public DateTime? LastGeneratedDate { get; set; }


    // Track the original start date for recurring schedules
    [Display(Name = "Original Start Date")]
    [DataType(DataType.DateTime)]
    public DateTime? OriginalStartDate { get; set; }


    // Number of occurrences generated
    [Display(Name = "Occurrences Generated")]
    public int OccurrencesGenerated { get; set; } = 0;


    // Max occurrences to generate (0 = unlimited)
    [Display(Name = "Max Occurrences")]
    public int MaxOccurrences { get; set; } = 0;


    // Navigation properties
    [ForeignKey("CourseId")]
    public virtual Course? Course { get; set; }


    // Many-to-many relationship with Students
    public virtual ICollection<ScheduleStudent> ScheduleStudents { get; set; } = [];


    // Not mapped property for multi-select binding
    [NotMapped]
    public int[]? StudentIds { get; set; }


    // Helper method to get next occurrence date
    [NotMapped]
    public DateTime? NextOccurrenceDate
    {
        get
        {
            if (!IsRecurring || string.IsNullOrEmpty(RecurrencePattern))
                return null;

            var lastDate = LastGeneratedDate ?? StartTime;

            return RecurrencePattern?.ToLower() switch
            {
                "weekly" => lastDate.AddDays(7),
                "bi-weekly" => lastDate.AddDays(14),
                "monthly" => lastDate.AddMonths(1),
                _ => null
            };
        }
    }


    // Attendance statistics (calculated properties)
    [NotMapped]
    public int TotalStudents
    {
        get
        {
            return ScheduleStudents?.Count ?? 0;
        }
    }


    [NotMapped]
    public int PresentCount
    {
        get
        {
            return ScheduleStudents?.Count(ss => ss.Status == AttendanceStatus.Present) ?? 0;
        }
    }


    [NotMapped]
    public int AbsentCount
    {
        get
        {
            return ScheduleStudents?.Count(ss => ss.Status == AttendanceStatus.Absent) ?? 0;
        }
    }


    [NotMapped]
    public int ExcusedCount
    {
        get
        {
            return ScheduleStudents?.Count(ss => ss.Status == AttendanceStatus.Excused) ?? 0;
        }
    }


    [NotMapped]
    public int LateCount
    {
        get
        {
            return ScheduleStudents?.Count(ss => ss.Status == AttendanceStatus.Late) ?? 0;
        }
    }


    [NotMapped]
    public int PendingCount
    {
        get
        {
            return ScheduleStudents?.Count(ss => ss.Status == AttendanceStatus.Pending) ?? 0;
        }
    }


    [NotMapped]
    public int AttendancePercentage
    {
        get
        {
            var total = PresentCount + AbsentCount + ExcusedCount + LateCount;
            if (total == 0) return 0;
            return (int)Math.Round(((double)(PresentCount + LateCount) / total) * 100);
        }
    }


    [NotMapped]
    public bool IsAttendanceCompleted
    {
        get
        {
            return ScheduleStudents != null &&
                   ScheduleStudents.All(ss => ss.Status != AttendanceStatus.Pending);
        }
    }
}