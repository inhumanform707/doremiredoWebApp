using doremiredoWebApp.Models;

namespace doremiredoWebApp.Models.ViewModels;

public class VendorsFilterViewModel
{
    public List<Vendor> Vendors { get; set; } = new();
    public string SearchTerm { get; set; } = string.Empty;
    public bool ShowActiveOnly { get; set; } = true;
    public int TotalActive { get; set; }
    public int TotalInactive { get; set; }
    public int TotalVendors { get; set; }
}