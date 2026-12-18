using doremiredoWebApp.Models;
using doremiredoWebApp.Enums;

namespace doremiredoWebApp.Models.ViewModels;

public class PaymentsFilterViewModel
{
    public List<Payment> Payments { get; set; } = new();
    public string SearchTerm { get; set; } = string.Empty;
    public int? SelectedYear { get; set; }
    public int? SelectedMonth { get; set; }
    public PaymentStatus? SelectedStatus { get; set; }
    public string SortBy { get; set; } = "dueDate";
    public string SortDirection { get; set; } = "asc";

    // Statistics
    public decimal TotalAmount { get; set; }
    public int TotalPayments { get; set; }
    public int PaidCount { get; set; }
    public int PendingCount { get; set; }
    public int OverdueCount { get; set; }
    public decimal MonthlyTotal { get; set; }
    public decimal YearlyTotal { get; set; }

    // Available options
    public List<int> AvailableYears { get; set; } = new();
    public List<int> AvailableMonths { get; set; } = new();
    public List<PaymentStatus> AvailableStatuses { get; set; } = new();
}