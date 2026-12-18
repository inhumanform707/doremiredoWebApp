using doremiredoWebApp.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace doremiredoWebApp.Models;

public class Expense
{
    [Key]
    public int ExpenseId { get; set; }


    [Required]
    public int VendorId { get; set; }


    [Required]
    [StringLength(255)]
    [Display(Name = "Expense Description")]
    public string Description { get; set; } = string.Empty;


    [Required]
    [DataType(DataType.Currency)]
    public decimal Amount { get; set; }


    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Payment Date")]
    public DateTime PaymentDate { get; set; } = DateTime.Now;


    [Required]
    [Display(Name = "Payment Method")]
    public PaymentMethod PaymentMethod { get; set; }


    [StringLength(50)]
    [Display(Name = "Invoice Number")]
    public string? InvoiceNumber { get; set; }


    [StringLength(500)]
    public string? Notes { get; set; }


    // Navigation properties
    [ForeignKey("VendorId")]
    public virtual Vendor? Vendor { get; set; }
}
