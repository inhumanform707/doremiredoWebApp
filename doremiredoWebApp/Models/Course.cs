using doremiredoWebApp.Enums;
using System.ComponentModel.DataAnnotations;

namespace doremiredoWebApp.Models;

public class Course
{
    [Key]
    public int CourseId { get; set; }


    [Required]
    [StringLength(200)]
    [Display(Name = "Course Name")]
    public string CourseName { get; set; } = string.Empty; // Removed 'required' keyword


    [Required]
    [DataType(DataType.Currency)]
    [Display(Name = "Price")]
    public decimal Price { get; set; } // Removed 'required' keyword


    [Required]
    [Display(Name = "Course Frequency")]
    public CourseFrequency Frequency { get; set; } = CourseFrequency.MonthlyPackage; // Default to MonthlyPackage


    [Required]
    [StringLength(500)]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty; // Removed 'required' keyword


    [Display(Name = "Max Students")]
    public int MaxStudents { get; set; }


    [Display(Name = "Is Active")]
    public bool IsActive { get; set; } = true;


    [DataType(DataType.Date)]
    [Display(Name = "Start Date")]
    public DateTime? StartDate { get; set; }


    [DataType(DataType.Date)]
    [Display(Name = "End Date")]
    public DateTime? EndDate { get; set; }


    [StringLength(255)]
    public string? Location { get; set; }


    // Navigation properties
    public virtual ICollection<Enrollment> Enrollments { get; set; } = [];

    public virtual ICollection<Schedule> Schedules { get; set; } = [];
}