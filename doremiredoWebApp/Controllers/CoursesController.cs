using doremiredoWebApp.Data;
using doremiredoWebApp.Enums;
using doremiredoWebApp.Models;
using doremiredoWebApp.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

public class CoursesController : Controller
{
    private readonly DoremiredoDbContext _context;

    public CoursesController(DoremiredoDbContext context)
    {
        _context = context;
    }

    // GET: COURSES with filtering
    public async Task<IActionResult> Index(string filter, string searchTerm)
    {
        // Default to "enrolled" if no filter specified
        string selectedFilter = string.IsNullOrEmpty(filter) ? "enrolled" : filter;

        // Start with base query including navigation properties
        var query = _context.Courses
            .Include(c => c.Enrollments)
                .ThenInclude(e => e.Student)
            .Include(c => c.Schedules)
            .AsQueryable();

        // Apply filter based on selection
        switch (selectedFilter.ToLower())
        {
            case "enrolled":
                // Show courses that have at least one active enrollment
                query = query.Where(c => c.Enrollments.Any(e => e.IsActive));
                break;
            case "monthly":
                query = query.Where(c => c.Frequency == CourseFrequency.MonthlyPackage);
                break;
            case "single":
                query = query.Where(c => c.Frequency == CourseFrequency.Single);
                break;
            case "inactive":
                // Show only inactive courses
                query = query.Where(c => c.IsActive == false);
                break;
            case "all":
            default:
                // No filter - show all courses
                break;
        }

        // Apply search filter if provided
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            searchTerm = searchTerm.Trim().ToLower();
            query = query.Where(c =>
                c.CourseName.ToLower().Contains(searchTerm) ||
                c.Description.ToLower().Contains(searchTerm) ||
                (c.Location != null && c.Location.ToLower().Contains(searchTerm)) ||
                c.Price.ToString().Contains(searchTerm)
            );
        }

        // Get courses
        var courses = await query.ToListAsync();

        // Sort: Active courses first, then inactive (for All view)
        if (selectedFilter.ToLower() == "all")
        {
            courses = courses
                .OrderByDescending(c => c.IsActive)
                .ThenBy(c => c.CourseName)
                .ToList();
        }
        else
        {
            courses = courses.OrderBy(c => c.CourseName).ToList();
        }

        // Get statistics
        var totalEnrolled = await _context.Courses.CountAsync(c => c.Enrollments.Any(e => e.IsActive));
        var totalMonthly = await _context.Courses.CountAsync(c => c.Frequency == CourseFrequency.MonthlyPackage);
        var totalSingle = await _context.Courses.CountAsync(c => c.Frequency == CourseFrequency.Single);
        var totalInactive = await _context.Courses.CountAsync(c => c.IsActive == false);
        var totalCourses = await _context.Courses.CountAsync();

        var viewModel = new CoursesFilterViewModel
        {
            Courses = courses,
            SelectedFilter = selectedFilter,
            SearchTerm = searchTerm ?? string.Empty,
            TotalEnrolled = totalEnrolled,
            TotalMonthly = totalMonthly,
            TotalSingle = totalSingle,
            TotalInactive = totalInactive,
            TotalCourses = totalCourses
        };

        return View(viewModel);
    }

    // GET: COURSES/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var course = await _context.Courses
            .Include(c => c.Enrollments)
                .ThenInclude(e => e.Student)
            .Include(c => c.Schedules)
            .FirstOrDefaultAsync(m => m.CourseId == id);

        if (course == null)
        {
            return NotFound();
        }

        return View(course);
    }

    // GET: COURSES/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: COURSES/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("CourseName,Price,Frequency,Description,MaxStudents,IsActive,StartDate,EndDate,Location")] Course course)
    {
        if (ModelState.IsValid)
        {
            _context.Add(course);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Course '{course.CourseName}' has been created successfully.";
            return RedirectToAction(nameof(Index));
        }
        return View(course);
    }

    // GET: COURSES/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var course = await _context.Courses.FindAsync(id);
        if (course == null)
        {
            return NotFound();
        }
        return View(course);
    }

    // POST: COURSES/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("CourseId,CourseName,Price,Frequency,Description,MaxStudents,IsActive,StartDate,EndDate,Location")] Course course)
    {
        if (id != course.CourseId)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(course);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Course '{course.CourseName}' has been updated successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CourseExists(course.CourseId))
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
        return View(course);
    }

    // GET: COURSES/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var course = await _context.Courses
            .Include(c => c.Enrollments)
                .ThenInclude(e => e.Student)
            .Include(c => c.Schedules)
            .FirstOrDefaultAsync(m => m.CourseId == id);
        if (course == null)
        {
            return NotFound();
        }

        // Check if course has any payments
        var hasPayments = await _context.Payments.AnyAsync(p => p.CourseId == id);
        ViewBag.HasPayments = hasPayments;

        return View(course);
    }

    // POST: COURSES/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            var course = await _context.Courses
                .Include(c => c.Enrollments)
                .Include(c => c.Schedules)
                .FirstOrDefaultAsync(c => c.CourseId == id);

            if (course == null)
            {
                return NotFound();
            }

            // Check if there are any payments for this course
            var hasPayments = await _context.Payments.AnyAsync(p => p.CourseId == id);
            if (hasPayments)
            {
                TempData["ErrorMessage"] = "Cannot delete this course because there are associated payments. Please deactivate the course instead.";
                return RedirectToAction(nameof(Index));
            }

            // Remove related enrollments first
            if (course.Enrollments != null && course.Enrollments.Any())
            {
                _context.Enrollments.RemoveRange(course.Enrollments);
            }

            // Remove related schedules
            if (course.Schedules != null && course.Schedules.Any())
            {
                _context.Schedules.RemoveRange(course.Schedules);
            }

            // Remove the course
            _context.Courses.Remove(course);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Course '{course.CourseName}' has been deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException ex)
        {
            // Check if it's a foreign key constraint violation
            if (ex.InnerException is SqlException sqlEx && sqlEx.Number == 547)
            {
                TempData["ErrorMessage"] = "Cannot delete this course because it has associated records. Please deactivate the course instead.";
            }
            else
            {
                TempData["ErrorMessage"] = "An error occurred while deleting the course. Please try again.";
            }
            return RedirectToAction(nameof(Index));
        }
    }

    // GET: COURSES/Deactivate/5
    public async Task<IActionResult> Deactivate(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var course = await _context.Courses
            .Include(c => c.Enrollments)
            .FirstOrDefaultAsync(c => c.CourseId == id);

        if (course == null)
        {
            return NotFound();
        }

        return View(course);
    }

    // POST: COURSES/Deactivate/5
    [HttpPost, ActionName("Deactivate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeactivateConfirmed(int id)
    {
        var course = await _context.Courses.FindAsync(id);
        if (course == null)
        {
            return NotFound();
        }

        course.IsActive = false;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Course '{course.CourseName}' has been deactivated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // GET: COURSES/Activate/5
    public async Task<IActionResult> Activate(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var course = await _context.Courses.FindAsync(id);
        if (course == null)
        {
            return NotFound();
        }

        return View(course);
    }

    // POST: COURSES/Activate/5
    [HttpPost, ActionName("Activate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActivateConfirmed(int id)
    {
        var course = await _context.Courses.FindAsync(id);
        if (course == null)
        {
            return NotFound();
        }

        course.IsActive = true;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Course '{course.CourseName}' has been activated successfully.";
        return RedirectToAction(nameof(Index));
    }

    private bool CourseExists(int id)
    {
        return _context.Courses.Any(e => e.CourseId == id);
    }
}