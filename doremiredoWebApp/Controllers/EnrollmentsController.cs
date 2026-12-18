using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using doremiredoWebApp.Models;
using doremiredoWebApp.Data;
using doremiredoWebApp.Enums;
using doremiredoWebApp.Models.ViewModels;

public class EnrollmentsController : Controller
{
    private readonly DoremiredoDbContext _context;

    public EnrollmentsController(DoremiredoDbContext context)
    {
        _context = context;
    }

    // GET: ENROLLMENTS with filtering
    public async Task<IActionResult> Index(string filter, string searchTerm)
    {
        // Default to "active" if no filter specified
        string selectedFilter = string.IsNullOrEmpty(filter) ? "active" : filter;

        // Start with base query including navigation properties
        var query = _context.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .AsQueryable();

        // Apply filter based on selection
        switch (selectedFilter.ToLower())
        {
            case "active":
                query = query.Where(e => e.IsActive);
                break;
            case "inactive":
                query = query.Where(e => !e.IsActive);
                break;
            case "monthly":
                query = query.Where(e => e.Course != null && e.Course.Frequency == CourseFrequency.MonthlyPackage);
                break;
            case "single":
                query = query.Where(e => e.Course != null && e.Course.Frequency == CourseFrequency.Single);
                break;
            case "all":
            default:
                // No filter - show all enrollments
                break;
        }

        // Apply search filter if provided
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            searchTerm = searchTerm.Trim().ToLower();
            query = query.Where(e =>
                (e.Student != null && (e.Student.FirstName.ToLower().Contains(searchTerm) || e.Student.LastName.ToLower().Contains(searchTerm))) ||
                (e.Course != null && e.Course.CourseName.ToLower().Contains(searchTerm))
            );
        }

        // Get enrollments
        var enrollments = await query.ToListAsync();

        // Get statistics
        var totalActive = await _context.Enrollments.CountAsync(e => e.IsActive);
        var totalInactive = await _context.Enrollments.CountAsync(e => !e.IsActive);
        var totalMonthly = await _context.Enrollments.CountAsync(e => e.Course != null && e.Course.Frequency == CourseFrequency.MonthlyPackage);
        var totalSingle = await _context.Enrollments.CountAsync(e => e.Course != null && e.Course.Frequency == CourseFrequency.Single);
        var totalEnrollments = await _context.Enrollments.CountAsync();

        var viewModel = new EnrollmentsFilterViewModel
        {
            Enrollments = enrollments,
            SelectedFilter = selectedFilter,
            SearchTerm = searchTerm ?? string.Empty,
            TotalActive = totalActive,
            TotalInactive = totalInactive,
            TotalMonthly = totalMonthly,
            TotalSingle = totalSingle,
            TotalEnrollments = totalEnrollments
        };

        return View(viewModel);
    }

    // GET: ENROLLMENTS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var enrollment = await _context.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .FirstOrDefaultAsync(m => m.EnrollmentId == id);
        if (enrollment == null)
        {
            return NotFound();
        }

        return View(enrollment);
    }

    // GET: ENROLLMENTS/Create
    public IActionResult Create()
    {
        ViewBag.StudentId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Students.Where(s => s.Status == StudentStatus.Active),
            "StudentId",
            "FullName");

        ViewBag.CourseId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Courses.Where(c => c.IsActive),
            "CourseId",
            "CourseName");

        return View();
    }

    // POST: ENROLLMENTS/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("StudentId,CourseId,EnrollmentDate,IsActive,Notes")] Enrollment enrollment)
    {
        if (ModelState.IsValid)
        {
            // Check if student is already enrolled in this course
            var existingEnrollment = await _context.Enrollments
                .FirstOrDefaultAsync(e => e.StudentId == enrollment.StudentId &&
                                          e.CourseId == enrollment.CourseId &&
                                          e.IsActive);

            if (existingEnrollment != null)
            {
                ModelState.AddModelError("", "This student is already enrolled in this course.");
                ViewBag.StudentId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
                    _context.Students.Where(s => s.Status == StudentStatus.Active),
                    "StudentId",
                    "FullName",
                    enrollment.StudentId);
                ViewBag.CourseId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
                    _context.Courses.Where(c => c.IsActive),
                    "CourseId",
                    "CourseName",
                    enrollment.CourseId);
                return View(enrollment);
            }

            // Add the enrollment
            _context.Add(enrollment);
            await _context.SaveChangesAsync();

            // Auto-create pending payment for MonthlyPackage courses
            var paymentCreated = await CreatePendingPaymentOnEnrollment(enrollment);

            if (paymentCreated)
            {
                TempData["SuccessMessage"] = $"Student successfully enrolled. Pending payment has been created.";
            }
            else
            {
                TempData["SuccessMessage"] = $"Student successfully enrolled in {enrollment.Course?.CourseName}.";
            }

            return RedirectToAction(nameof(Index));
        }

        ViewBag.StudentId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Students.Where(s => s.Status == StudentStatus.Active),
            "StudentId",
            "FullName",
            enrollment.StudentId);
        ViewBag.CourseId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Courses.Where(c => c.IsActive),
            "CourseId",
            "CourseName",
            enrollment.CourseId);

        return View(enrollment);
    }

    // Helper method to create pending payment on enrollment
    private async Task<bool> CreatePendingPaymentOnEnrollment(Enrollment enrollment)
    {
        try
        {
            // Get the course
            var course = await _context.Courses.FindAsync(enrollment.CourseId);

            if (course == null)
            {
                Console.WriteLine($"❌ Course not found for EnrollmentId: {enrollment.EnrollmentId}");
                return false;
            }

            Console.WriteLine($"✅ Course found: {course.CourseName}, Frequency: {course.Frequency}");

            // Only create for MonthlyPackage courses
            if (course.Frequency == CourseFrequency.MonthlyPackage)
            {
                Console.WriteLine($"✅ Course is MonthlyPackage - proceeding with payment creation");

                // Check if a pending payment already exists for this enrollment
                var existingPayment = await _context.Payments
                    .FirstOrDefaultAsync(p => p.StudentId == enrollment.StudentId &&
                                              p.CourseId == enrollment.CourseId &&
                                              p.Status == PaymentStatus.Pending);

                if (existingPayment != null)
                {
                    Console.WriteLine($"⚠️ Pending payment already exists with ID: {existingPayment.PaymentId}");
                    return false;
                }

                // Calculate NextDueDate based on EnrollmentDate
                var nextDueDate = enrollment.EnrollmentDate.AddMonths(1);

                Console.WriteLine($"📅 EnrollmentDate: {enrollment.EnrollmentDate:MMM dd, yyyy}");
                Console.WriteLine($"📅 NextDueDate: {nextDueDate:MMM dd, yyyy}");

                var firstPayment = new Payment
                {
                    StudentId = enrollment.StudentId,
                    CourseId = enrollment.CourseId,
                    Amount = course.Price,
                    PaymentDate = null,
                    NextDueDate = nextDueDate,
                    PaymentMethod = PaymentMethod.Cash,
                    Status = PaymentStatus.Pending,
                    Notes = $"Auto-generated from enrollment on {enrollment.EnrollmentDate:MMM dd, yyyy}",
                    TransactionId = null
                };

                Console.WriteLine($"💳 Creating payment: StudentId={firstPayment.StudentId}, CourseId={firstPayment.CourseId}, Amount={firstPayment.Amount}, NextDueDate={firstPayment.NextDueDate:MMM dd, yyyy}");

                _context.Payments.Add(firstPayment);
                await _context.SaveChangesAsync();

                Console.WriteLine($"✅ Payment saved successfully with ID: {firstPayment.PaymentId}");
                return true;
            }
            else
            {
                Console.WriteLine($"❌ Course is NOT MonthlyPackage. Frequency: {course.Frequency}");
                return false;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ EXCEPTION: {ex.Message}");
            Console.WriteLine($"   StackTrace: {ex.StackTrace}");
            return false;
        }
    }

    // GET: ENROLLMENTS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var enrollment = await _context.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .FirstOrDefaultAsync(e => e.EnrollmentId == id);

        if (enrollment == null)
        {
            return NotFound();
        }

        ViewBag.StudentId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Students.Where(s => s.Status == StudentStatus.Active),
            "StudentId",
            "FullName",
            enrollment.StudentId);

        ViewBag.CourseId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Courses.Where(c => c.IsActive),
            "CourseId",
            "CourseName",
            enrollment.CourseId);

        return View(enrollment);
    }

    // POST: ENROLLMENTS/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("EnrollmentId,StudentId,CourseId,EnrollmentDate,IsActive,Notes")] Enrollment enrollment)
    {
        if (id != enrollment.EnrollmentId)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(enrollment);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!EnrollmentExists(enrollment.EnrollmentId))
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

        ViewBag.StudentId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Students.Where(s => s.Status == StudentStatus.Active),
            "StudentId",
            "FullName",
            enrollment.StudentId);

        ViewBag.CourseId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Courses.Where(c => c.IsActive),
            "CourseId",
            "CourseName",
            enrollment.CourseId);

        return View(enrollment);
    }

    // GET: ENROLLMENTS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var enrollment = await _context.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .FirstOrDefaultAsync(m => m.EnrollmentId == id);
        if (enrollment == null)
        {
            return NotFound();
        }

        return View(enrollment);
    }

    // POST: ENROLLMENTS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var enrollment = await _context.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .FirstOrDefaultAsync(e => e.EnrollmentId == id);

        if (enrollment != null)
        {
            var studentName = enrollment.Student?.FullName ?? "Unknown Student";
            var courseName = enrollment.Course?.CourseName ?? "Unknown Course";
            _context.Enrollments.Remove(enrollment);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Enrollment for '{studentName}' in '{courseName}' deleted successfully.";
        }
        else
        {
            TempData["ErrorMessage"] = "Enrollment not found.";
        }

        return RedirectToAction(nameof(Index));
    }

    private bool EnrollmentExists(int id)
    {
        return _context.Enrollments.Any(e => e.EnrollmentId == id);
    }

    // Debug
    [HttpGet]
    public async Task<IActionResult> DebugEnrollment(int enrollmentId)
    {
        var enrollment = await _context.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .FirstOrDefaultAsync(e => e.EnrollmentId == enrollmentId);

        if (enrollment == null)
            return NotFound();

        // Check if payments exist for this student/course
        var payments = await _context.Payments
            .Where(p => p.StudentId == enrollment.StudentId && p.CourseId == enrollment.CourseId)
            .ToListAsync();

        var result = new
        {
            enrollment = new
            {
                enrollment.EnrollmentId,
                enrollment.StudentId,
                studentName = enrollment.Student?.FullName,
                enrollment.CourseId,
                courseName = enrollment.Course?.CourseName,
                frequency = enrollment.Course?.Frequency.ToString(),
                frequencyValue = (int?)enrollment.Course?.Frequency,
                isMonthlyPackage = enrollment.Course?.Frequency == CourseFrequency.MonthlyPackage,
                enrollment.IsActive,
                enrollment.EnrollmentDate
            },
            payments = payments.Select(p => new
            {
                p.PaymentId,
                p.Status,
                p.Amount,
                p.NextDueDate,
                p.PaymentDate,
                p.Notes
            }),
            paymentCount = payments.Count
        };

        return Json(result);
    }

    // POST: ENROLLMENTS/BulkAction
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkAction(string action, string ids)
    {
        if (string.IsNullOrEmpty(ids))
        {
            TempData["ErrorMessage"] = "No enrollments selected.";
            return RedirectToAction(nameof(Index));
        }

        var idList = ids.Split(',').Select(int.Parse).ToList();
        var enrollments = await _context.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .Where(e => idList.Contains(e.EnrollmentId))
            .ToListAsync();

        if (!enrollments.Any())
        {
            TempData["ErrorMessage"] = "No enrollments found.";
            return RedirectToAction(nameof(Index));
        }

        switch (action?.ToLower())
        {
            case "activate":
                foreach (var enrollment in enrollments)
                {
                    enrollment.IsActive = true;
                }
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{enrollments.Count} enrollment(s) activated successfully.";
                break;

            case "deactivate":
                foreach (var enrollment in enrollments)
                {
                    enrollment.IsActive = false;
                }
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{enrollments.Count} enrollment(s) deactivated successfully.";
                break;

            case "delete":
                _context.Enrollments.RemoveRange(enrollments);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{enrollments.Count} enrollment(s) deleted successfully.";
                break;

            default:
                TempData["ErrorMessage"] = "Invalid action.";
                break;
        }

        return RedirectToAction(nameof(Index));
    }
}