using doremiredoWebApp.Data;
using doremiredoWebApp.Enums;
using doremiredoWebApp.Models;
using doremiredoWebApp.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class StudentsController : Controller
{
    private readonly DoremiredoDbContext _context;

    public StudentsController(DoremiredoDbContext context)
    {
        _context = context;
    }

    // GET: STUDENTS with filtering
    public async Task<IActionResult> Index(bool? showActive, string searchTerm)
    {
        // Default to showing active students only
        bool showActiveOnly = showActive ?? true;

        // Start with base query including navigation properties
        var query = _context.Students
            .Include(s => s.Enrollments)
                .ThenInclude(e => e.Course)
            .Include(s => s.Payments)
                .ThenInclude(p => p.Course)
            .Include(s => s.ScheduleStudents)
                .ThenInclude(ss => ss.Schedule)
            .AsQueryable();

        // Filter by status
        if (showActiveOnly)
        {
            query = query.Where(s => s.Status == StudentStatus.Active);
        }
        else
        {
            query = query.Where(s => s.Status != StudentStatus.Active);
        }

        // Apply search filter if provided
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            searchTerm = searchTerm.Trim().ToLower();
            query = query.Where(s =>
                s.FirstName.ToLower().Contains(searchTerm) ||
                s.LastName.ToLower().Contains(searchTerm) ||
                (s.Email != null && s.Email.ToLower().Contains(searchTerm)) ||
                (s.Phone != null && s.Phone.Contains(searchTerm)) ||
                (s.Address != null && s.Address.ToLower().Contains(searchTerm))
            );
        }

        // Get students
        var students = await query.ToListAsync();

        // Get statistics
        var totalActive = await _context.Students.CountAsync(s => s.Status == StudentStatus.Active);
        var totalInactive = await _context.Students.CountAsync(s => s.Status != StudentStatus.Active);
        var totalStudents = await _context.Students.CountAsync();

        var viewModel = new StudentsFilterViewModel
        {
            Students = students,
            ShowActiveOnly = showActiveOnly,
            SearchTerm = searchTerm ?? string.Empty,
            TotalActive = totalActive,
            TotalInactive = totalInactive,
            TotalStudents = totalStudents
        };

        return View(viewModel);
    }

    // GET: STUDENTS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var student = await _context.Students
            .Include(s => s.Enrollments)
                .ThenInclude(e => e.Course)
            .Include(s => s.Payments)
                .ThenInclude(p => p.Course)
            .Include(s => s.ScheduleStudents)
                .ThenInclude(ss => ss.Schedule)
            .FirstOrDefaultAsync(m => m.StudentId == id);

        if (student == null)
        {
            return NotFound();
        }

        return View(student);
    }

    // GET: STUDENTS/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: STUDENTS/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("FirstName,LastName,Email,Phone,Address,DateOfBirth,Status,RegistrationDate,Notes")] Student student)
    {
        if (ModelState.IsValid)
        {
            _context.Add(student);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(student);
    }

    // GET: STUDENTS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var student = await _context.Students.FindAsync(id);
        if (student == null)
        {
            return NotFound();
        }
        return View(student);
    }

    // POST: STUDENTS/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("StudentId,FirstName,LastName,Email,Phone,Address,DateOfBirth,Status,RegistrationDate,Notes")] Student student)
    {
        if (id != student.StudentId)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(student);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!StudentExists(student.StudentId))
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
        return View(student);
    }

    // GET: STUDENTS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var student = await _context.Students
            .Include(s => s.Enrollments)
                .ThenInclude(e => e.Course)
            .Include(s => s.Payments)
                .ThenInclude(p => p.Course)
            .Include(s => s.ScheduleStudents)
                .ThenInclude(ss => ss.Schedule)
            .FirstOrDefaultAsync(m => m.StudentId == id);
        if (student == null)
        {
            return NotFound();
        }

        return View(student);
    }

    // POST: STUDENTS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var student = await _context.Students.FindAsync(id);
        if (student != null)
        {
            _context.Students.Remove(student);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Student '{student.FullName}' deleted successfully.";
        }
        else
        {
            TempData["ErrorMessage"] = "Student not found.";
        }

        return RedirectToAction(nameof(Index));
    }

    private bool StudentExists(int id)
    {
        return _context.Students.Any(e => e.StudentId == id);
    }

    // GET: STUDENTS/AttendanceReport/5
    public async Task<IActionResult> AttendanceReport(int? id, int? year, int? month, string? status)
    {
        if (id == null)
        {
            return NotFound();
        }

        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentId == id);

        if (student == null)
        {
            return NotFound();
        }

        // Get ALL ScheduleStudents for this student
        var allScheduleStudents = await _context.ScheduleStudents
            .Include(ss => ss.Schedule)
                .ThenInclude(sch => sch.Course)
            .Where(ss => ss.StudentId == id)
            .ToListAsync();

        // Get available years and months from the actual schedule dates
        var availableYears = allScheduleStudents
            .Where(ss => ss.Schedule != null)
            .Select(ss => ss.Schedule.StartTime.Year)
            .Distinct()
            .OrderByDescending(y => y)
            .ToList();

        var availableMonths = Enumerable.Range(1, 12).ToList();

        // Apply filters based on Schedule.StartTime (actual class date)
        var filteredSchedules = allScheduleStudents.AsQueryable();

        if (year.HasValue)
        {
            filteredSchedules = filteredSchedules.Where(ss =>
                ss.Schedule != null && ss.Schedule.StartTime.Year == year.Value);
        }

        if (month.HasValue)
        {
            filteredSchedules = filteredSchedules.Where(ss =>
                ss.Schedule != null && ss.Schedule.StartTime.Month == month.Value);
        }

        if (!string.IsNullOrEmpty(status))
        {
            if (Enum.TryParse<AttendanceStatus>(status, out var statusEnum))
            {
                filteredSchedules = filteredSchedules.Where(ss => ss.Status == statusEnum);
            }
        }

        var scheduleStudents = filteredSchedules
            .OrderByDescending(ss => ss.Schedule!.StartTime)
            .ToList();

        // Calculate statistics for filtered data
        var totalSchedules = scheduleStudents.Count;
        var presentCount = scheduleStudents.Count(ss => ss.Status == AttendanceStatus.Present);
        var absentCount = scheduleStudents.Count(ss => ss.Status == AttendanceStatus.Absent);
        var lateCount = scheduleStudents.Count(ss => ss.Status == AttendanceStatus.Late);
        var excusedCount = scheduleStudents.Count(ss => ss.Status == AttendanceStatus.Excused);
        var pendingCount = scheduleStudents.Count(ss => ss.Status == AttendanceStatus.Pending);

        var attendedCount = presentCount + lateCount;
        var completionPercentage = totalSchedules > 0
            ? (int)Math.Round(((double)attendedCount / totalSchedules) * 100)
            : 0;

        // All-time stats for comparison
        var allTimeTotal = allScheduleStudents.Count;
        var allTimeAttended = allScheduleStudents.Count(ss =>
            ss.Status == AttendanceStatus.Present || ss.Status == AttendanceStatus.Late);
        var allTimePercentage = allTimeTotal > 0
            ? (int)Math.Round(((double)allTimeAttended / allTimeTotal) * 100)
            : 0;

        var viewModel = new AttendanceFilterViewModel
        {
            StudentId = student.StudentId,
            StudentName = student.FullName,
            Email = student.Email ?? string.Empty,
            Phone = student.Phone ?? string.Empty,
            ScheduleStudents = scheduleStudents,
            SelectedYear = year,
            SelectedMonth = month,
            SelectedStatus = status,
            TotalClasses = totalSchedules,
            PresentCount = presentCount,
            AbsentCount = absentCount,
            LateCount = lateCount,
            ExcusedCount = excusedCount,
            PendingCount = pendingCount,
            AttendedCount = attendedCount,
            AttendancePercentage = completionPercentage,
            AvailableYears = availableYears,
            AvailableMonths = availableMonths,
            AllTimeTotalClasses = allTimeTotal,
            AllTimeAttendancePercentage = allTimePercentage
        };

        return View(viewModel);
    }

    // GET: STUDENTS/AttendanceDashboard
    public async Task<IActionResult> AttendanceDashboard(int? year, int? month, string? studentName)
    {
        // Get all active students
        var students = await _context.Students
            .Where(s => s.Status == StudentStatus.Active)
            .ToListAsync();

        var dashboardData = new List<StudentAttendanceViewModel>();

        // Get available years for filter
        var availableYears = await _context.ScheduleStudents
            .Include(ss => ss.Schedule)
            .Where(ss => ss.Schedule != null)
            .Select(ss => ss.Schedule.StartTime.Year)
            .Distinct()
            .OrderByDescending(y => y)
            .ToListAsync();

        // Get list of available student names for dropdown
        var availableStudents = students
            .Select(s => new { s.StudentId, s.FullName })
            .OrderBy(s => s.FullName)
            .ToList();

        foreach (var student in students)
        {
            // Apply student name filter
            if (!string.IsNullOrEmpty(studentName) &&
                !student.FullName.ToLower().Contains(studentName.ToLower()))
            {
                continue;
            }

            // Get all ScheduleStudents for this student
            var allScheduleStudents = await _context.ScheduleStudents
                .Include(ss => ss.Schedule)
                    .ThenInclude(sch => sch.Course)
                .Where(ss => ss.StudentId == student.StudentId)
                .ToListAsync();

            // Apply filters by Schedule.StartTime (actual class date)
            var filtered = allScheduleStudents.AsQueryable();

            if (year.HasValue)
            {
                filtered = filtered.Where(ss => ss.Schedule != null && ss.Schedule.StartTime.Year == year.Value);
            }

            if (month.HasValue)
            {
                filtered = filtered.Where(ss => ss.Schedule != null && ss.Schedule.StartTime.Month == month.Value);
            }

            var scheduleStudents = filtered.ToList();

            var totalClasses = scheduleStudents.Count;
            var presentCount = scheduleStudents.Count(ss => ss.Status == AttendanceStatus.Present);
            var absentCount = scheduleStudents.Count(ss => ss.Status == AttendanceStatus.Absent);
            var lateCount = scheduleStudents.Count(ss => ss.Status == AttendanceStatus.Late);
            var excusedCount = scheduleStudents.Count(ss => ss.Status == AttendanceStatus.Excused);
            var pendingCount = scheduleStudents.Count(ss => ss.Status == AttendanceStatus.Pending);
            var attendedCount = presentCount + lateCount;
            var attendancePercentage = totalClasses > 0
                ? (int)Math.Round(((double)attendedCount / totalClasses) * 100)
                : 0;

            dashboardData.Add(new StudentAttendanceViewModel
            {
                StudentId = student.StudentId,
                StudentName = student.FullName,
                Email = student.Email ?? string.Empty,
                Phone = student.Phone ?? string.Empty,
                ScheduleStudents = scheduleStudents,
                TotalClasses = totalClasses,
                PresentCount = presentCount,
                AbsentCount = absentCount,
                LateCount = lateCount,
                ExcusedCount = excusedCount,
                PendingCount = pendingCount,
                AttendancePercentage = attendancePercentage
            });
        }

        ViewBag.SelectedYear = year;
        ViewBag.SelectedMonth = month;
        ViewBag.SelectedStudentName = studentName;
        ViewBag.AvailableYears = availableYears;
        ViewBag.AvailableMonths = Enumerable.Range(1, 12).ToList();
        ViewBag.AvailableStudents = availableStudents;

        return View(dashboardData.OrderByDescending(s => s.AttendancePercentage).ToList());
    }

    // GET: STUDENTS/ExportAttendanceReport/5
    public async Task<IActionResult> ExportAttendanceReport(int id, int? year, int? month)
    {
        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentId == id);

        if (student == null)
        {
            return NotFound();
        }

        var allScheduleStudents = await _context.ScheduleStudents
            .Include(ss => ss.Schedule)
                .ThenInclude(sch => sch.Course)
            .Where(ss => ss.StudentId == id)
            .ToListAsync();

        // Apply filters
        var filtered = allScheduleStudents.AsQueryable();

        if (year.HasValue)
        {
            filtered = filtered.Where(ss => ss.Schedule != null && ss.Schedule.StartTime.Year == year.Value);
        }

        if (month.HasValue)
        {
            filtered = filtered.Where(ss => ss.Schedule != null && ss.Schedule.StartTime.Month == month.Value);
        }

        var scheduleStudents = filtered.OrderByDescending(ss => ss.Schedule!.StartTime).ToList();

        // Build CSV
        var csv = new System.Text.StringBuilder();
        csv.AppendLine("Attendance Report for " + student.FullName);
        csv.AppendLine($"Generated: {DateTime.Now:dd MMM yyyy HH:mm}");

        if (year.HasValue || month.HasValue)
        {
            csv.AppendLine($"Period: {(month.HasValue ? System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(month.Value) : "All months")} {(year.HasValue ? year.Value.ToString() : "")}");
        }
        else
        {
            csv.AppendLine("Period: All time");
        }

        csv.AppendLine("");
        csv.AppendLine("Class Date,Time,Course,Title,Status,Check-in,Notes");

        foreach (var ss in scheduleStudents)
        {
            // USE SCHEDULE DATE/TIME - not AttendanceDate!
            var classDate = ss.Schedule?.StartTime.ToString("dd MMM yyyy") ?? "N/A";
            var classTime = ss.Schedule?.StartTime.ToString(@"HH\:mm") ?? "N/A";
            var course = ss.Schedule?.Course?.CourseName ?? "N/A";
            var title = ss.Schedule?.Title ?? "N/A";
            var status = ss.Status.ToString();
            var checkIn = ss.CheckInTime?.ToString(@"hh\:mm") ?? "-";
            var notes = ss.Notes ?? "";

            csv.AppendLine($"\"{classDate}\",\"{classTime}\",\"{course}\",\"{title}\",\"{status}\",\"{checkIn}\",\"{notes}\"");
        }

        var fileName = $"AttendanceReport_{student.FullName}_{DateTime.Now:yyyyMMdd}.csv";
        return File(System.Text.Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", fileName);
    }

    // GET: STUDENTS/ExportAttendanceReport/5
    public async Task<IActionResult> ExportAttendanceReport(int id)
    {
        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentId == id);

        if (student == null)
        {
            return NotFound();
        }

        var scheduleStudents = await _context.ScheduleStudents
            .Include(ss => ss.Schedule)
                .ThenInclude(sch => sch.Course)
            .Where(ss => ss.StudentId == id)
            .ToListAsync();

        // Build CSV
        var csv = new System.Text.StringBuilder();
        csv.AppendLine("Attendance Report for " + student.FullName);
        csv.AppendLine($"Generated: {DateTime.Now:dd MMM yyyy HH:mm}");
        csv.AppendLine("");
        csv.AppendLine("Date,Course,Title,Status,Check-in,Notes");

        foreach (var ss in scheduleStudents.OrderByDescending(ss => ss.AttendanceDate ?? ss.Schedule.StartTime))
        {
            var date = ss.AttendanceDate?.ToString("dd MMM yyyy") ?? ss.Schedule?.StartTime.ToString("dd MMM yyyy") ?? "N/A";
            var course = ss.Schedule?.Course?.CourseName ?? "N/A";
            var title = ss.Schedule?.Title ?? "N/A";
            var status = ss.Status.ToString();
            var checkIn = ss.CheckInTime?.ToString(@"hh\:mm") ?? "-";
            var notes = ss.Notes ?? "";

            csv.AppendLine($"\"{date}\",\"{course}\",\"{title}\",\"{status}\",\"{checkIn}\",\"{notes}\"");
        }

        var fileName = $"AttendanceReport_{student.FullName}_{DateTime.Now:yyyyMMdd}.csv";
        return File(System.Text.Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", fileName);
    }

    // POST: STUDENTS/BulkAction
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkAction(string action, string ids)
    {
        if (string.IsNullOrEmpty(ids))
        {
            TempData["ErrorMessage"] = "No students selected.";
            return RedirectToAction(nameof(Index));
        }

        var idList = ids.Split(',').Select(int.Parse).ToList();
        var students = await _context.Students
            .Where(s => idList.Contains(s.StudentId))
            .ToListAsync();

        if (!students.Any())
        {
            TempData["ErrorMessage"] = "No students found.";
            return RedirectToAction(nameof(Index));
        }

        switch (action?.ToLower())
        {
            case "activate":
                foreach (var student in students)
                {
                    student.Status = StudentStatus.Active;
                }
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{students.Count} student(s) activated successfully.";
                break;

            case "deactivate":
                foreach (var student in students)
                {
                    student.Status = StudentStatus.Inactive;
                }
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{students.Count} student(s) deactivated successfully.";
                break;

            case "delete":
                _context.Students.RemoveRange(students);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{students.Count} student(s) deleted successfully.";
                break;

            default:
                TempData["ErrorMessage"] = "Invalid action.";
                break;
        }

        return RedirectToAction(nameof(Index));
    }

}