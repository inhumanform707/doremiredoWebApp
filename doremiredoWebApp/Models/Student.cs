using doremiredoWebApp.Enums;
using System.ComponentModel.DataAnnotations;

namespace doremiredoWebApp.Models;

public class Student
{
    [Key]
    public int StudentId { get; set; }


    [Required]
    [StringLength(100)]
    [Display(Name = "First Name")]
    public required string FirstName { get; set; }


    [Required]
    [StringLength(100)]
    [Display(Name = "Last Name")]
    public required string LastName { get; set; }


    [EmailAddress]
    [StringLength(150)]
    public string? Email { get; set; }


    [Phone]
    [StringLength(20)]
    public string? Phone { get; set; }


    [StringLength(255)]
    public string? Address { get; set; }


    [DataType(DataType.Date)]
    [Display(Name = "Date of Birth")]
    public DateTime? DateOfBirth { get; set; }


    [Display(Name = "Active Status")]
    public StudentStatus Status { get; set; } = StudentStatus.Active;


    [DataType(DataType.Date)]
    [Display(Name = "Registration Date")]
    public DateTime RegistrationDate { get; set; } = DateTime.Now;


    [StringLength(500)]
    public string? Notes { get; set; }


    // Navigation properties
    public virtual ICollection<Enrollment> Enrollments { get; set; } = [];

    public virtual ICollection<Payment> Payments { get; set; } = [];

    public virtual ICollection<ScheduleStudent> ScheduleStudents { get; set; } = [];


    // Calculated property for age
    public int? Age
    {
        get
        {
            if (!DateOfBirth.HasValue) return null;
            var today = DateTime.Today;
            var age = today.Year - DateOfBirth.Value.Year;
            if (DateOfBirth.Value.Date > today.AddYears(-age)) age--;
            return age;
        }
    }


    // Age group property for pie chart
    public string AgeGroup
    {
        get
        {
            if (!Age.HasValue) return "Unknown";
            if (Age < 18) return "Under 18";
            if (Age <= 25) return "18-25";
            if (Age <= 35) return "26-35";
            if (Age <= 50) return "36-50";
            return "50+";
        }
    }


    public string FullName => $"{FirstName} {LastName}";
}
