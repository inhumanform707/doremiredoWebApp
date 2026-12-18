using System.ComponentModel.DataAnnotations;

namespace doremiredoWebApp.Models;

public class Vendor
{
    [Key]
    public int VendorId { get; set; }


    [Required]
    [StringLength(200)]
    [Display(Name = "Vendor Name")]
    public string Name { get; set; } = string.Empty;


    [StringLength(500)]
    public string? Description { get; set; }


    [EmailAddress]
    [StringLength(150)]
    public string? Email { get; set; }


    [Phone]
    [StringLength(20)]
    public string? Phone { get; set; }


    [StringLength(255)]
    public string? Address { get; set; }


    [StringLength(100)]
    public string? ContactPerson { get; set; }


    [Display(Name = "Is Active")]
    public bool IsActive { get; set; } = true;


    // Navigation properties
    public virtual ICollection<Expense> Expenses { get; set; } = [];

}
