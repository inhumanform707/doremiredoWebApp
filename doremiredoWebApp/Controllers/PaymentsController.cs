using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using doremiredoWebApp.Models;
using doremiredoWebApp.Data;
using doremiredoWebApp.Enums;
using doremiredoWebApp.Models.ViewModels;

public class PaymentsController : Controller
{
    private readonly DoremiredoDbContext _context;

    public PaymentsController(DoremiredoDbContext context)
    {
        _context = context;
    }

    // GET: PAYMENTS with filtering and sorting
    public async Task<IActionResult> Index(int? year, int? month, PaymentStatus? status, string searchTerm, string sortBy, string sortDirection, int? studentId)
    {
        // Default to current month if no filters
        var currentDate = DateTime.Now;
        int currentYear = year ?? currentDate.Year;
        int currentMonth = month ?? currentDate.Month;

        // Start with base query including navigation properties
        var query = _context.Payments
            .Include(p => p.Student)
            .Include(p => p.Course)
            .AsQueryable();

        // NEW: Filter by student if provided
        if (studentId.HasValue)
        {
            query = query.Where(p => p.StudentId == studentId.Value);
            // Store student name for display
            var student = await _context.Students.FindAsync(studentId.Value);
            ViewBag.StudentName = student?.FullName ?? "Student";
            ViewBag.StudentId = studentId.Value;
            ViewBag.StudentFilter = true;
        }

        // Filter by year and month using PaymentDate (NOT NextDueDate)
        if (year.HasValue)
        {
            query = query.Where(p => p.PaymentDate != null && p.PaymentDate.Value.Year == year.Value);
        }
        if (month.HasValue)
        {
            query = query.Where(p => p.PaymentDate != null && p.PaymentDate.Value.Month == month.Value);
        }

        // Filter by status
        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }

        // Apply search filter
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            searchTerm = searchTerm.Trim().ToLower();
            query = query.Where(p =>
                (p.Student != null && (p.Student.FirstName.ToLower().Contains(searchTerm) || p.Student.LastName.ToLower().Contains(searchTerm))) ||
                (p.Course != null && p.Course.CourseName.ToLower().Contains(searchTerm)) ||
                p.Amount.ToString().Contains(searchTerm) ||
                (p.TransactionId != null && p.TransactionId.ToLower().Contains(searchTerm))
            );
        }

        // Apply sorting
        switch (sortBy?.ToLower())
        {
            case "student":
                if (sortDirection == "desc")
                    query = query.OrderByDescending(p => p.Student.FirstName).ThenByDescending(p => p.Student.LastName);
                else
                    query = query.OrderBy(p => p.Student.FirstName).ThenBy(p => p.Student.LastName);
                break;
            case "course":
                if (sortDirection == "desc")
                    query = query.OrderByDescending(p => p.Course.CourseName);
                else
                    query = query.OrderBy(p => p.Course.CourseName);
                break;
            case "amount":
                if (sortDirection == "desc")
                    query = query.OrderByDescending(p => p.Amount);
                else
                    query = query.OrderBy(p => p.Amount);
                break;
            case "paymentdate":
                if (sortDirection == "desc")
                    query = query.OrderByDescending(p => p.PaymentDate);
                else
                    query = query.OrderBy(p => p.PaymentDate);
                break;
            case "status":
                if (sortDirection == "desc")
                    query = query.OrderByDescending(p => p.Status);
                else
                    query = query.OrderBy(p => p.Status);
                break;
            default: // paymentDate
                if (sortDirection == "desc")
                    query = query.OrderByDescending(p => p.PaymentDate);
                else
                    query = query.OrderBy(p => p.PaymentDate);
                break;
        }

        // Get payments
        var payments = await query.ToListAsync();

        // Calculate statistics - use PaymentDate for monthly/yearly totals
        var totalAmount = payments.Sum(p => p.Amount);
        var totalPayments = payments.Count;
        var paidCount = payments.Count(p => p.Status == PaymentStatus.Paid);
        var pendingCount = payments.Count(p => p.Status == PaymentStatus.Pending);
        var overdueCount = payments.Count(p => p.Status == PaymentStatus.Overdue);

        // Monthly and yearly totals based on PaymentDate
        var monthlyTotal = payments
            .Where(p => p.PaymentDate != null && p.PaymentDate.Value.Month == currentMonth && p.PaymentDate.Value.Year == currentYear)
            .Sum(p => p.Amount);
        var yearlyTotal = payments
            .Where(p => p.PaymentDate != null && p.PaymentDate.Value.Year == currentYear)
            .Sum(p => p.Amount);

        // Get available years from PaymentDate
        var availableYears = await _context.Payments
            .Where(p => p.PaymentDate != null)
            .Select(p => p.PaymentDate.Value.Year)
            .Distinct()
            .OrderByDescending(y => y)
            .ToListAsync();
        if (!availableYears.Any())
        {
            availableYears.Add(DateTime.Now.Year);
        }

        // Get available months
        var availableMonths = Enumerable.Range(1, 12).ToList();

        // Get available statuses
        var availableStatuses = Enum.GetValues(typeof(PaymentStatus)).Cast<PaymentStatus>().ToList();

        var viewModel = new PaymentsFilterViewModel
        {
            Payments = payments,
            SearchTerm = searchTerm ?? string.Empty,
            SelectedYear = year,
            SelectedMonth = month,
            SelectedStatus = status,
            SortBy = sortBy ?? "paymentDate",
            SortDirection = sortDirection ?? "desc",
            TotalAmount = totalAmount,
            TotalPayments = totalPayments,
            PaidCount = paidCount,
            PendingCount = pendingCount,
            OverdueCount = overdueCount,
            MonthlyTotal = monthlyTotal,
            YearlyTotal = yearlyTotal,
            AvailableYears = availableYears,
            AvailableMonths = availableMonths,
            AvailableStatuses = availableStatuses
        };

        return View(viewModel);
    }

    // GET: PAYMENTS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var payment = await _context.Payments
            .Include(p => p.Student)
            .Include(p => p.Course)
            .FirstOrDefaultAsync(m => m.PaymentId == id);
        if (payment == null)
        {
            return NotFound();
        }

        return View(payment);
    }

    // GET: PAYMENTS/Create
    public IActionResult Create()
    {
        // Populate dropdowns
        ViewBag.StudentId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Students.Where(s => s.Status == StudentStatus.Active),
            "StudentId",
            "FullName");

        ViewBag.CourseId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Courses.Where(c => c.IsActive),
            "CourseId",
            "CourseName");

        // Set default values
        var payment = new Payment();
        payment.NextDueDate = DateTime.Now.AddDays(30); // Set default next due date to 30 days from now
        payment.PaymentDate = DateTime.Now;

        return View(payment);
    }

    // POST: PAYMENTS/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("StudentId,CourseId,Amount,PaymentDate,NextDueDate,PaymentMethod,Status,Notes,TransactionId")] Payment payment)
    {
        if (ModelState.IsValid)
        {
            _context.Add(payment);
            await _context.SaveChangesAsync();

            // If this payment is marked as Paid, create next payment for MonthlyPackage courses
            if (payment.Status == PaymentStatus.Paid)
            {
                await CreateNextPayment(payment);
            }

            return RedirectToAction(nameof(Index));
        }

        // Repopulate dropdowns if validation fails
        ViewBag.StudentId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Students.Where(s => s.Status == StudentStatus.Active),
            "StudentId",
            "FullName",
            payment.StudentId);

        ViewBag.CourseId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Courses.Where(c => c.IsActive),
            "CourseId",
            "CourseName",
            payment.CourseId);

        return View(payment);
    }

    // GET: PAYMENTS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var payment = await _context.Payments.FindAsync(id);
        if (payment == null)
        {
            return NotFound();
        }

        // Populate dropdowns
        ViewBag.StudentId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Students.Where(s => s.Status == StudentStatus.Active),
            "StudentId",
            "FullName",
            payment.StudentId);

        ViewBag.CourseId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Courses.Where(c => c.IsActive),
            "CourseId",
            "CourseName",
            payment.CourseId);

        return View(payment);
    }

    // POST: PAYMENTS/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("PaymentId,StudentId,CourseId,Amount,PaymentDate,NextDueDate,PaymentMethod,Status,Notes,TransactionId")] Payment payment)
    {
        if (id != payment.PaymentId)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                // Get the original payment before update to check if status changed
                var originalPayment = await _context.Payments
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.PaymentId == id);

                _context.Update(payment);
                await _context.SaveChangesAsync();

                // If status changed to Paid and original wasn't paid, create next payment for monthly packages
                if (payment.Status == PaymentStatus.Paid &&
                    originalPayment != null &&
                    originalPayment.Status != PaymentStatus.Paid)
                {
                    await CreateNextPayment(payment);
                }
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!PaymentExists(id))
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

        // Repopulate dropdowns if validation fails
        ViewBag.StudentId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Students.Where(s => s.Status == StudentStatus.Active),
            "StudentId",
            "FullName",
            payment.StudentId);

        ViewBag.CourseId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Courses.Where(c => c.IsActive),
            "CourseId",
            "CourseName",
            payment.CourseId);

        return View(payment);
    }

    // GET: PAYMENTS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var payment = await _context.Payments
            .Include(p => p.Student)
            .Include(p => p.Course)
            .FirstOrDefaultAsync(m => m.PaymentId == id);
        if (payment == null)
        {
            return NotFound();
        }

        return View(payment);
    }

    // POST: PAYMENTS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var payment = await _context.Payments.FindAsync(id);
        if (payment != null)
        {
            _context.Payments.Remove(payment);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Payment of {payment.Amount.ToString("C")} for {payment.Student?.FullName} deleted successfully.";
        }
        else
        {
            TempData["ErrorMessage"] = "Payment not found.";
        }

        return RedirectToAction(nameof(Index));
    }

    // Helper method to create next payment for monthly packages
    private async Task CreateNextPayment(Payment currentPayment)
    {
        try
        {
            // Get the course to check frequency
            var course = await _context.Courses.FindAsync(currentPayment.CourseId);

            if (course == null)
            {
                return;
            }

            // Only create next payment for MonthlyPackage courses
            if (course.Frequency == CourseFrequency.MonthlyPackage)
            {
                // Calculate next due date (add 1 month to the current due date)
                var nextDueDate = currentPayment.NextDueDate.AddMonths(1);

                // Check if a pending payment for next month already exists
                var existingPayment = await _context.Payments
                    .FirstOrDefaultAsync(p => p.StudentId == currentPayment.StudentId &&
                                              p.CourseId == currentPayment.CourseId &&
                                              p.NextDueDate.Year == nextDueDate.Year &&
                                              p.NextDueDate.Month == nextDueDate.Month &&
                                              p.Status == PaymentStatus.Pending);

                // Also check if there's already a paid payment for next month
                var existingPaidPayment = await _context.Payments
                    .FirstOrDefaultAsync(p => p.StudentId == currentPayment.StudentId &&
                                              p.CourseId == currentPayment.CourseId &&
                                              p.NextDueDate.Year == nextDueDate.Year &&
                                              p.NextDueDate.Month == nextDueDate.Month &&
                                              p.Status == PaymentStatus.Paid);

                if (existingPayment == null && existingPaidPayment == null)
                {
                    var nextPayment = new Payment
                    {
                        StudentId = currentPayment.StudentId,
                        CourseId = currentPayment.CourseId,
                        Amount = currentPayment.Amount,
                        PaymentDate = null,
                        NextDueDate = nextDueDate,
                        PaymentMethod = currentPayment.PaymentMethod,
                        Status = PaymentStatus.Pending,
                        Notes = $"Auto-generated for {nextDueDate:MMM yyyy} (Next month's payment)",
                        TransactionId = null
                    };

                    _context.Payments.Add(nextPayment);
                    await _context.SaveChangesAsync();
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error creating next payment: {ex.Message}");
        }
    }

    private bool PaymentExists(int id)
    {
        return _context.Payments.Any(e => e.PaymentId == id);
    }

    // POST: PAYMENTS/BulkAction
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkAction(string action, string ids)
    {
        if (string.IsNullOrEmpty(ids))
        {
            TempData["ErrorMessage"] = "No payments selected.";
            return RedirectToAction(nameof(Index));
        }

        var idList = ids.Split(',').Select(int.Parse).ToList();
        var payments = await _context.Payments
            .Include(p => p.Student)
            .Include(p => p.Course)
            .Where(p => idList.Contains(p.PaymentId))
            .ToListAsync();

        if (!payments.Any())
        {
            TempData["ErrorMessage"] = "No payments found.";
            return RedirectToAction(nameof(Index));
        }

        switch (action?.ToLower())
        {
            case "delete":
                _context.Payments.RemoveRange(payments);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{payments.Count} payment(s) deleted successfully.";
                break;

            case "markpaid":
                foreach (var payment in payments)
                {
                    payment.Status = PaymentStatus.Paid;
                    payment.PaymentDate = DateTime.Now;
                }
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{payments.Count} payment(s) marked as Paid successfully.";
                break;

            case "markpending":
                foreach (var payment in payments)
                {
                    payment.Status = PaymentStatus.Pending;
                }
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{payments.Count} payment(s) marked as Pending successfully.";
                break;

            default:
                TempData["ErrorMessage"] = "Invalid action.";
                break;
        }

        return RedirectToAction(nameof(Index));
    }
}