using doremiredoWebApp.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace doremiredoWebApp.Models;

public class ScheduleStudent
{
    [Key]
    public int ScheduleStudentId { get; set; }


    [Required]
    public int ScheduleId { get; set; }


    [Required]
    public int StudentId { get; set; }


    [DataType(DataType.Date)]
    [Display(Name = "Attendance Date")]
    public DateTime? AttendanceDate { get; set; }


    [Display(Name = "Attendance Status")]
    public AttendanceStatus Status { get; set; } = AttendanceStatus.Pending;


    [DataType(DataType.Time)]
    [Display(Name = "Check-in Time")]
    public TimeSpan? CheckInTime { get; set; }


    [DataType(DataType.Time)]
    [Display(Name = "Check-out Time")]
    public TimeSpan? CheckOutTime { get; set; }


    [StringLength(500)]
    public string? Notes { get; set; }


    // Navigation properties
    [ForeignKey("ScheduleId")]
    public virtual Schedule? Schedule { get; set; }


    [ForeignKey("StudentId")]
    public virtual Student? Student { get; set; }
}