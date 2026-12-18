using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace doremiredoWebApp.Models;

public class Enrollment
{
    [Key]
    public int EnrollmentId { get; set; }


    [Required]
    public int StudentId { get; set; }


    [Required]
    public int CourseId { get; set; }


    [DataType(DataType.Date)]
    [Display(Name = "Enrollment Date")]
    public DateTime EnrollmentDate { get; set; } = DateTime.Now;


    [Display(Name = "Is Active")]
    public bool IsActive { get; set; } = true;


    [StringLength(500)]
    public string? Notes { get; set; }


    // Navigation properties
    [ForeignKey("StudentId")]
    public virtual Student? Student { get; set; }


    [ForeignKey("CourseId")]
    public virtual Course? Course { get; set; }
}
