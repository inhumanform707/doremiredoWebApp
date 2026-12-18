using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using doremiredoWebApp.Models;
using doremiredoWebApp.Data;
using doremiredoWebApp.Enums;
using doremiredoWebApp.Models.ViewModels;

public class ExpensesController : Controller
{
    private readonly DoremiredoDbContext _context;

    public ExpensesController(DoremiredoDbContext context)
    {
        _context = context;
    }

    // GET: EXPENSES with filtering and sorting
    public async Task<IActionResult> Index(int? year, int? month, PaymentMethod? paymentMethod, string searchTerm, string sortBy, string sortDirection)
    {
        // Default to current month if no filters
        var currentDate = DateTime.Now;
        int currentYear = year ?? currentDate.Year;
        int currentMonth = month ?? currentDate.Month;

        // Start with base query including navigation properties
        var query = _context.Expenses
            .Include(e => e.Vendor)
            .AsQueryable();

        // Filter by year and month using PaymentDate
        if (year.HasValue)
        {
            query = query.Where(e => e.PaymentDate.Year == year.Value);
        }
        if (month.HasValue)
        {
            query = query.Where(e => e.PaymentDate.Month == month.Value);
        }

        // Filter by payment method
        if (paymentMethod.HasValue)
        {
            query = query.Where(e => e.PaymentMethod == paymentMethod.Value);
        }

        // Apply search filter
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            searchTerm = searchTerm.Trim().ToLower();
            query = query.Where(e =>
                (e.Vendor != null && e.Vendor.Name.ToLower().Contains(searchTerm)) ||
                e.Description.ToLower().Contains(searchTerm) ||
                e.Amount.ToString().Contains(searchTerm) ||
                (e.InvoiceNumber != null && e.InvoiceNumber.ToLower().Contains(searchTerm)) ||
                (e.Notes != null && e.Notes.ToLower().Contains(searchTerm))
            );
        }

        // Apply sorting
        switch (sortBy?.ToLower())
        {
            case "vendor":
                if (sortDirection == "desc")
                    query = query.OrderByDescending(e => e.Vendor.Name);
                else
                    query = query.OrderBy(e => e.Vendor.Name);
                break;
            case "description":
                if (sortDirection == "desc")
                    query = query.OrderByDescending(e => e.Description);
                else
                    query = query.OrderBy(e => e.Description);
                break;
            case "amount":
                if (sortDirection == "desc")
                    query = query.OrderByDescending(e => e.Amount);
                else
                    query = query.OrderBy(e => e.Amount);
                break;
            case "paymentmethod":
                if (sortDirection == "desc")
                    query = query.OrderByDescending(e => e.PaymentMethod);
                else
                    query = query.OrderBy(e => e.PaymentMethod);
                break;
            default: // paymentDate
                if (sortDirection == "desc")
                    query = query.OrderByDescending(e => e.PaymentDate);
                else
                    query = query.OrderBy(e => e.PaymentDate);
                break;
        }

        // Get expenses
        var expenses = await query.ToListAsync();

        // Calculate statistics
        var totalAmount = expenses.Sum(e => e.Amount);
        var totalExpenses = expenses.Count;
        var monthlyTotal = expenses
            .Where(e => e.PaymentDate.Month == currentMonth && e.PaymentDate.Year == currentYear)
            .Sum(e => e.Amount);
        var yearlyTotal = expenses
            .Where(e => e.PaymentDate.Year == currentYear)
            .Sum(e => e.Amount);

        // Get available years
        var availableYears = await _context.Expenses
            .Select(e => e.PaymentDate.Year)
            .Distinct()
            .OrderByDescending(y => y)
            .ToListAsync();
        if (!availableYears.Any())
        {
            availableYears.Add(DateTime.Now.Year);
        }

        // Get available months
        var availableMonths = Enumerable.Range(1, 12).ToList();

        // Get available payment methods
        var availablePaymentMethods = Enum.GetValues(typeof(PaymentMethod)).Cast<PaymentMethod>().ToList();

        var viewModel = new ExpensesFilterViewModel
        {
            Expenses = expenses,
            SearchTerm = searchTerm ?? string.Empty,
            SelectedYear = year,
            SelectedMonth = month,
            SelectedPaymentMethod = paymentMethod,
            SortBy = sortBy ?? "paymentDate",
            SortDirection = sortDirection ?? "desc",
            TotalAmount = totalAmount,
            TotalExpenses = totalExpenses,
            MonthlyTotal = monthlyTotal,
            YearlyTotal = yearlyTotal,
            AvailableYears = availableYears,
            AvailableMonths = availableMonths,
            AvailablePaymentMethods = availablePaymentMethods
        };

        return View(viewModel);
    }

    // GET: EXPENSES/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var expense = await _context.Expenses
            .Include(e => e.Vendor)
            .FirstOrDefaultAsync(m => m.ExpenseId == id);
        if (expense == null)
        {
            return NotFound();
        }

        return View(expense);
    }

    // GET: EXPENSES/Create
    public IActionResult Create()
    {
        // Populate dropdown with active vendors
        ViewBag.VendorId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Vendors.Where(v => v.IsActive),
            "VendorId",
            "Name");

        return View();
    }

    // POST: EXPENSES/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("VendorId,Description,Amount,PaymentDate,PaymentMethod,InvoiceNumber,Notes")] Expense expense)
    {
        if (ModelState.IsValid)
        {
            _context.Add(expense);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Expense '{expense.Description}' created successfully.";
            return RedirectToAction(nameof(Index));
        }

        // Repopulate dropdown if validation fails
        ViewBag.VendorId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Vendors.Where(v => v.IsActive),
            "VendorId",
            "Name",
            expense.VendorId);

        return View(expense);
    }

    // GET: EXPENSES/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var expense = await _context.Expenses.FindAsync(id);
        if (expense == null)
        {
            return NotFound();
        }

        // Populate dropdown with active vendors
        ViewBag.VendorId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Vendors.Where(v => v.IsActive),
            "VendorId",
            "Name",
            expense.VendorId);

        return View(expense);
    }

    // POST: EXPENSES/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("ExpenseId,VendorId,Description,Amount,PaymentDate,PaymentMethod,InvoiceNumber,Notes")] Expense expense)
    {
        if (id != expense.ExpenseId)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(expense);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Expense '{expense.Description}' updated successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ExpenseExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }

        // Repopulate dropdown if validation fails
        ViewBag.VendorId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Vendors.Where(v => v.IsActive),
            "VendorId",
            "Name",
            expense.VendorId);

        return View(expense);
    }

    // GET: EXPENSES/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var expense = await _context.Expenses
            .Include(e => e.Vendor)
            .FirstOrDefaultAsync(m => m.ExpenseId == id);
        if (expense == null)
        {
            return NotFound();
        }

        return View(expense);
    }

    // POST: EXPENSES/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var expense = await _context.Expenses
            .Include(e => e.Vendor)
            .FirstOrDefaultAsync(e => e.ExpenseId == id);

        if (expense != null)
        {
            var vendorName = expense.Vendor?.Name ?? "Unknown Vendor";
            var description = expense.Description ?? "No description";
            var amount = expense.Amount.ToString("C");

            _context.Expenses.Remove(expense);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Expense '{description}' for {vendorName} ({amount}) deleted successfully.";
        }
        else
        {
            TempData["ErrorMessage"] = "Expense not found.";
        }

        return RedirectToAction(nameof(Index));
    }

    private bool ExpenseExists(int id)
    {
        return _context.Expenses.Any(e => e.ExpenseId == id);
    }
}