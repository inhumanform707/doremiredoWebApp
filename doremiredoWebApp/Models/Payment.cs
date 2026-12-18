using doremiredoWebApp.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace doremiredoWebApp.Models;

public class Payment
{
    [Key]
    public int PaymentId { get; set; }


    [Required]
    public int StudentId { get; set; }


    [Required]
    public int CourseId { get; set; }


    [Required]
    [DataType(DataType.Currency)]
    public decimal Amount { get; set; }


    [DataType(DataType.Date)]
    [Display(Name = "Payment Date")]
    public DateTime? PaymentDate { get; set; }


    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Next Payment Due Date")]
    public DateTime NextDueDate { get; set; }  // Renamed from DueDate


    [Required]
    [Display(Name = "Payment Method")]
    public PaymentMethod PaymentMethod { get; set; }


    [Display(Name = "Payment Status")]
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;


    [StringLength(500)]
    public string? Notes { get; set; }


    [StringLength(100)]
    [Display(Name = "Transaction ID")]
    public string? TransactionId { get; set; }


    // Navigation properties
    [ForeignKey("StudentId")]
    public virtual Student? Student { get; set; }


    [ForeignKey("CourseId")]
    public virtual Course? Course { get; set; }


    // Calculated property for overdue check
    public bool IsOverdue
    {
        get
        {
            return NextDueDate < DateTime.Now && Status != PaymentStatus.Paid;
        }
    }

    public bool IsDueSoon
    {
        get
        {
            var daysUntilDue = (NextDueDate - DateTime.Now).Days;
            return daysUntilDue <= 3 && daysUntilDue >= 0 && Status != PaymentStatus.Paid;
        }
    }
}