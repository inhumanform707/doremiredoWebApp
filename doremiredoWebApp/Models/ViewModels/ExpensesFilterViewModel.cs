using doremiredoWebApp.Models;
using doremiredoWebApp.Enums;

namespace doremiredoWebApp.Models.ViewModels;

public class ExpensesFilterViewModel
{
    public List<Expense> Expenses { get; set; } = new();
    public string SearchTerm { get; set; } = string.Empty;
    public int? SelectedYear { get; set; }
    public int? SelectedMonth { get; set; }
    public PaymentMethod? SelectedPaymentMethod { get; set; }
    public string SortBy { get; set; } = "paymentDate";
    public string SortDirection { get; set; } = "desc";

    // Statistics
    public decimal TotalAmount { get; set; }
    public int TotalExpenses { get; set; }
    public decimal MonthlyTotal { get; set; }
    public decimal YearlyTotal { get; set; }

    // Available options
    public List<int> AvailableYears { get; set; } = new();
    public List<int> AvailableMonths { get; set; } = new();
    public List<PaymentMethod> AvailablePaymentMethods { get; set; } = new();
}