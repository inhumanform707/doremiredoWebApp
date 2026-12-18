using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using doremiredoWebApp.Models;
using doremiredoWebApp.Data;
using doremiredoWebApp.Enums;
using doremiredoWebApp.Models.ViewModels;

public class SchedulesController : Controller
{
    private readonly DoremiredoDbContext _context;

    public SchedulesController(DoremiredoDbContext context)
    {
        _context = context;
    }

    // GET: SCHEDULES with filtering
    public async Task<IActionResult> Index(string filter, string searchTerm)
    {
        // Default to "today" if no filter specified
        string selectedFilter = string.IsNullOrEmpty(filter) ? "all" : filter;

        // Get date ranges
        var today = DateTime.Today;
        var startOfWeek = GetStartOfWeek(today);
        var endOfWeek = startOfWeek.AddDays(6);
        var startOfMonth = new DateTime(today.Year, today.Month, 1);
        var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

        // Start with base query including navigation properties
        var query = _context.Schedules
            .Include(s => s.Course)
            .Include(s => s.ScheduleStudents)
                .ThenInclude(ss => ss.Student)
            .AsQueryable();

        // Apply filter based on selection
        switch (selectedFilter.ToLower())
        {
            case "today":
                query = query.Where(s => s.StartTime.Date == today);
                break;
            case "week":
                query = query.Where(s => s.StartTime.Date >= startOfWeek && s.StartTime.Date <= endOfWeek);
                break;
            case "month":
                query = query.Where(s => s.StartTime.Date >= startOfMonth && s.StartTime.Date <= endOfMonth);
                break;
            case "all":
            default:
                // No filter - show all schedules
                break;
        }

        // Apply search filter if provided
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            searchTerm = searchTerm.Trim().ToLower();
            query = query.Where(s =>
                (s.Course != null && s.Course.CourseName.ToLower().Contains(searchTerm)) ||
                s.Title.ToLower().Contains(searchTerm) ||
                s.Instructor.ToLower().Contains(searchTerm) ||
                s.Location.ToLower().Contains(searchTerm) ||
                // Search by student name
                s.ScheduleStudents.Any(ss =>
                    ss.Student != null &&
                    (ss.Student.FirstName.ToLower().Contains(searchTerm) ||
                     ss.Student.LastName.ToLower().Contains(searchTerm)))
            );
        }

        // Apply sorting (by date)
        query = query.OrderBy(s => s.StartTime);

        // Get schedules
        var schedules = await query.ToListAsync();

        // Get statistics
        var totalToday = await _context.Schedules.CountAsync(s => s.StartTime.Date == today);
        var totalWeek = await _context.Schedules.CountAsync(s => s.StartTime.Date >= startOfWeek && s.StartTime.Date <= endOfWeek);
        var totalMonth = await _context.Schedules.CountAsync(s => s.StartTime.Date >= startOfMonth && s.StartTime.Date <= endOfMonth);
        var totalSchedules = await _context.Schedules.CountAsync();

        var viewModel = new SchedulesFilterViewModel
        {
            Schedules = schedules,
            SelectedFilter = selectedFilter,
            SearchTerm = searchTerm ?? string.Empty,
            TotalToday = totalToday,
            TotalWeek = totalWeek,
            TotalMonth = totalMonth,
            TotalSchedules = totalSchedules,
            SelectedDate = today,
            StartOfWeek = startOfWeek,
            EndOfWeek = endOfWeek,
            StartOfMonth = startOfMonth,
            EndOfMonth = endOfMonth
        };

        return View(viewModel);
    }

    // GET: SCHEDULES/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var schedule = await _context.Schedules
            .Include(s => s.Course)
            .Include(s => s.ScheduleStudents)
                .ThenInclude(ss => ss.Student)
            .FirstOrDefaultAsync(m => m.ScheduleId == id);
        if (schedule == null)
        {
            return NotFound();
        }

        return View(schedule);
    }

    // GET: SCHEDULES/Create
    public IActionResult Create()
    {
        // Populate dropdown with active courses
        ViewBag.CourseId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Courses.Where(c => c.IsActive),
            "CourseId",
            "CourseName");

        // Populate multi-select list with active students
        ViewBag.StudentIds = new Microsoft.AspNetCore.Mvc.Rendering.MultiSelectList(
            _context.Students.Where(s => s.Status == StudentStatus.Active),
            "StudentId",
            "FullName");

        // Set default values
        var schedule = new Schedule();
        schedule.StartTime = DateTime.Now.AddDays(1).Date.AddHours(10);
        schedule.EndTime = DateTime.Now.AddDays(1).Date.AddHours(11);
        schedule.MaxOccurrences = 0;

        return View(schedule);
    }

    // POST: SCHEDULES/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("CourseId,Title,StartTime,EndTime,Location,Description,Instructor,IsRecurring,RecurrencePattern,MaxOccurrences")] Schedule schedule, int[] selectedStudents)
    {
        // Validate that EndTime is after StartTime
        if (schedule.EndTime <= schedule.StartTime)
        {
            ModelState.AddModelError("EndTime", "End time must be after start time.");
        }

        if (ModelState.IsValid)
        {
            // Set recurring fields
            if (schedule.IsRecurring)
            {
                schedule.OriginalStartDate = schedule.StartTime;
                schedule.LastGeneratedDate = schedule.StartTime;
                schedule.OccurrencesGenerated = 0;
            }
            else
            {
                schedule.RecurrencePattern = null;
                schedule.MaxOccurrences = 0;
                schedule.OriginalStartDate = null;
                schedule.LastGeneratedDate = null;
                schedule.OccurrencesGenerated = 0;
            }

            _context.Add(schedule);
            await _context.SaveChangesAsync();

            // Add selected students to schedule
            if (selectedStudents != null && selectedStudents.Any())
            {
                foreach (var studentId in selectedStudents)
                {
                    var scheduleStudent = new ScheduleStudent
                    {
                        ScheduleId = schedule.ScheduleId,
                        StudentId = studentId,
                        Status = AttendanceStatus.Pending
                    };
                    _context.ScheduleStudents.Add(scheduleStudent);
                }
                await _context.SaveChangesAsync();
            }

            TempData["SuccessMessage"] = $"Schedule '{schedule.Title}' created successfully.";
            return RedirectToAction(nameof(Index));
        }

        // Repopulate dropdowns if validation fails
        ViewBag.CourseId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Courses.Where(c => c.IsActive),
            "CourseId",
            "CourseName",
            schedule.CourseId);

        ViewBag.StudentIds = new Microsoft.AspNetCore.Mvc.Rendering.MultiSelectList(
            _context.Students.Where(s => s.Status == StudentStatus.Active),
            "StudentId",
            "FullName",
            selectedStudents);

        return View(schedule);
    }

    // GET: SCHEDULES/Edit/5
    public async Task<IActionResult> Edit(int? id, string returnUrl = null)
    {
        if (id == null)
        {
            return NotFound();
        }

        var schedule = await _context.Schedules
            .Include(s => s.ScheduleStudents)
            .FirstOrDefaultAsync(s => s.ScheduleId == id);
        if (schedule == null)
        {
            return NotFound();
        }

        // Store return URL in ViewBag
        ViewBag.ReturnUrl = returnUrl;

        // Populate dropdown with active courses
        ViewBag.CourseId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Courses.Where(c => c.IsActive),
            "CourseId",
            "CourseName",
            schedule.CourseId);

        // Get selected student IDs
        var selectedStudentIds = schedule.ScheduleStudents.Select(ss => ss.StudentId).ToArray();

        // Populate checkbox list with active students
        ViewBag.StudentIds = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Students.Where(s => s.Status == StudentStatus.Active),
            "StudentId",
            "FullName");

        ViewBag.SelectedStudentIds = selectedStudentIds;

        return View(schedule);
    }

    // POST: SCHEDULES/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("ScheduleId,CourseId,Title,StartTime,EndTime,Location,Description,Instructor,IsRecurring,RecurrencePattern,MaxOccurrences")] Schedule schedule, int[] selectedStudents, string returnUrl = null)
    {
        if (id != schedule.ScheduleId)
        {
            return NotFound();
        }

        // Validate that EndTime is after StartTime
        if (schedule.EndTime <= schedule.StartTime)
        {
            ModelState.AddModelError("EndTime", "End time must be after start time.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                // Get existing schedule with students
                var existingSchedule = await _context.Schedules
                    .Include(s => s.ScheduleStudents)
                    .FirstOrDefaultAsync(s => s.ScheduleId == id);

                if (existingSchedule == null)
                {
                    return NotFound();
                }

                // Update schedule properties
                _context.Entry(existingSchedule).CurrentValues.SetValues(schedule);

                // If recurring, ensure fields are set
                if (existingSchedule.IsRecurring && existingSchedule.OriginalStartDate == null)
                {
                    existingSchedule.OriginalStartDate = schedule.StartTime;
                    existingSchedule.LastGeneratedDate = schedule.StartTime;
                    existingSchedule.OccurrencesGenerated = 0;
                }

                // Update students - remove all existing
                _context.ScheduleStudents.RemoveRange(existingSchedule.ScheduleStudents);

                // Add selected students
                if (selectedStudents != null && selectedStudents.Any())
                {
                    foreach (var studentId in selectedStudents)
                    {
                        var scheduleStudent = new ScheduleStudent
                        {
                            ScheduleId = existingSchedule.ScheduleId,
                            StudentId = studentId,
                            Status = AttendanceStatus.Pending
                        };
                        _context.ScheduleStudents.Add(scheduleStudent);
                    }
                }

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Schedule '{schedule.Title}' updated successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ScheduleExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            // Redirect based on returnUrl
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction(nameof(Index));
        }

        // Repopulate dropdowns if validation fails
        ViewBag.ReturnUrl = returnUrl;
        ViewBag.CourseId = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Courses.Where(c => c.IsActive),
            "CourseId",
            "CourseName",
            schedule.CourseId);

        ViewBag.StudentIds = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            _context.Students.Where(s => s.Status == StudentStatus.Active),
            "StudentId",
            "FullName");

        return View(schedule);
    }

    // GET: SCHEDULES/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var schedule = await _context.Schedules
            .Include(s => s.Course)
            .Include(s => s.ScheduleStudents)
                .ThenInclude(ss => ss.Student)
            .FirstOrDefaultAsync(m => m.ScheduleId == id);
        if (schedule == null)
        {
            return NotFound();
        }

        return View(schedule);
    }

    // POST: SCHEDULES/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var schedule = await _context.Schedules
            .Include(s => s.Course)
            .Include(s => s.ScheduleStudents)
            .FirstOrDefaultAsync(s => s.ScheduleId == id);

        if (schedule != null)
        {
            var courseName = schedule.Course?.CourseName ?? "Unknown Course";

            // Remove all associated ScheduleStudents first
            if (schedule.ScheduleStudents != null)
            {
                _context.ScheduleStudents.RemoveRange(schedule.ScheduleStudents);
            }

            _context.Schedules.Remove(schedule);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Schedule '{schedule.Title}' for '{courseName}' deleted successfully.";
        }
        else
        {
            TempData["ErrorMessage"] = "Schedule not found.";
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: SCHEDULES/GenerateNextOccurrence/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateNextOccurrence(int id)
    {
        var originalSchedule = await _context.Schedules
            .Include(s => s.Course)
            .Include(s => s.ScheduleStudents)
            .FirstOrDefaultAsync(s => s.ScheduleId == id);

        if (originalSchedule == null)
        {
            return NotFound();
        }

        if (!originalSchedule.IsRecurring)
        {
            TempData["ErrorMessage"] = "This schedule is not recurring.";
            return RedirectToAction(nameof(Index));
        }

        // Check if max occurrences reached
        if (originalSchedule.MaxOccurrences > 0 &&
            originalSchedule.OccurrencesGenerated >= originalSchedule.MaxOccurrences)
        {
            TempData["ErrorMessage"] = "Maximum number of occurrences has been reached.";
            return RedirectToAction(nameof(Index));
        }

        // Calculate next start and end times
        var nextStart = originalSchedule.NextOccurrenceDate;
        if (!nextStart.HasValue)
        {
            TempData["ErrorMessage"] = "Unable to calculate next occurrence date.";
            return RedirectToAction(nameof(Index));
        }

        var duration = originalSchedule.EndTime - originalSchedule.StartTime;
        var nextEnd = nextStart.Value.Add(duration);

        // Create new schedule
        var newSchedule = new Schedule
        {
            CourseId = originalSchedule.CourseId,
            Title = originalSchedule.Title,
            StartTime = nextStart.Value,
            EndTime = nextEnd,
            Location = originalSchedule.Location,
            Description = originalSchedule.Description,
            Instructor = originalSchedule.Instructor,
            IsRecurring = false,
            RecurrencePattern = null,
            OriginalStartDate = originalSchedule.OriginalStartDate ?? originalSchedule.StartTime,
            LastGeneratedDate = nextStart.Value,
            OccurrencesGenerated = 0,
            MaxOccurrences = 0
        };

        _context.Schedules.Add(newSchedule);
        await _context.SaveChangesAsync();

        // Copy students to new schedule
        if (originalSchedule.ScheduleStudents != null && originalSchedule.ScheduleStudents.Any())
        {
            foreach (var student in originalSchedule.ScheduleStudents)
            {
                var scheduleStudent = new ScheduleStudent
                {
                    ScheduleId = newSchedule.ScheduleId,
                    StudentId = student.StudentId,
                    Status = AttendanceStatus.Pending
                };
                _context.ScheduleStudents.Add(scheduleStudent);
            }
            await _context.SaveChangesAsync();
        }

        // Update original schedule's occurrence count
        originalSchedule.OccurrencesGenerated++;
        originalSchedule.LastGeneratedDate = nextStart.Value;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Next occurrence created for {nextStart.Value:MMM dd, yyyy hh:mm tt}";
        return RedirectToAction(nameof(Index));
    }

    // POST: SCHEDULES/GenerateMultipleOccurrences/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateMultipleOccurrences(int id, int count = 3)
    {
        var originalSchedule = await _context.Schedules
            .Include(s => s.Course)
            .Include(s => s.ScheduleStudents)
            .FirstOrDefaultAsync(s => s.ScheduleId == id);

        if (originalSchedule == null)
        {
            return NotFound();
        }

        if (!originalSchedule.IsRecurring)
        {
            TempData["ErrorMessage"] = "This schedule is not recurring.";
            return RedirectToAction(nameof(Index));
        }

        var createdCount = 0;
        var currentStart = originalSchedule.NextOccurrenceDate ?? originalSchedule.StartTime.AddDays(7);
        var duration = originalSchedule.EndTime - originalSchedule.StartTime;

        for (int i = 0; i < count; i++)
        {
            // Check if max occurrences reached
            if (originalSchedule.MaxOccurrences > 0 &&
                originalSchedule.OccurrencesGenerated >= originalSchedule.MaxOccurrences)
            {
                break;
            }

            var nextEnd = currentStart.Add(duration);

            var newSchedule = new Schedule
            {
                CourseId = originalSchedule.CourseId,
                Title = originalSchedule.Title,
                StartTime = currentStart,
                EndTime = nextEnd,
                Location = originalSchedule.Location,
                Description = originalSchedule.Description,
                Instructor = originalSchedule.Instructor,
                IsRecurring = false,
                RecurrencePattern = null,
                OriginalStartDate = originalSchedule.OriginalStartDate ?? originalSchedule.StartTime,
                LastGeneratedDate = currentStart,
                OccurrencesGenerated = 0,
                MaxOccurrences = 0
            };

            _context.Schedules.Add(newSchedule);
            await _context.SaveChangesAsync();

            // Copy students
            if (originalSchedule.ScheduleStudents != null && originalSchedule.ScheduleStudents.Any())
            {
                foreach (var student in originalSchedule.ScheduleStudents)
                {
                    var scheduleStudent = new ScheduleStudent
                    {
                        ScheduleId = newSchedule.ScheduleId,
                        StudentId = student.StudentId,
                        Status = AttendanceStatus.Pending
                    };
                    _context.ScheduleStudents.Add(scheduleStudent);
                }
                await _context.SaveChangesAsync();
            }

            originalSchedule.OccurrencesGenerated++;
            originalSchedule.LastGeneratedDate = currentStart;

            // Calculate next occurrence
            currentStart = originalSchedule.RecurrencePattern?.ToLower() switch
            {
                "weekly" => currentStart.AddDays(7),
                "bi-weekly" => currentStart.AddDays(14),
                "monthly" => currentStart.AddMonths(1),
                _ => currentStart.AddDays(7)
            };

            createdCount++;
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Created {createdCount} new occurrences.";
        return RedirectToAction(nameof(Index));
    }

    // GET: SCHEDULES/ManageAttendance/5
    public async Task<IActionResult> ManageAttendance(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var schedule = await _context.Schedules
            .Include(s => s.Course)
            .Include(s => s.ScheduleStudents)
                .ThenInclude(ss => ss.Student)
            .FirstOrDefaultAsync(s => s.ScheduleId == id);

        if (schedule == null)
        {
            return NotFound();
        }

        return View(schedule);
    }

    // POST: SCHEDULES/UpdateAttendance
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAttendance(int scheduleId, int[] studentIds, AttendanceStatus[] statuses, string[] notes)
    {
        try
        {
            for (int i = 0; i < studentIds.Length; i++)
            {
                var scheduleStudent = await _context.ScheduleStudents
                    .FirstOrDefaultAsync(ss => ss.ScheduleId == scheduleId && ss.StudentId == studentIds[i]);

                if (scheduleStudent != null)
                {
                    scheduleStudent.Status = statuses[i];
                    scheduleStudent.AttendanceDate = DateTime.Today;

                    // Auto-set check-in time for Present/Late
                    if ((statuses[i] == AttendanceStatus.Present || statuses[i] == AttendanceStatus.Late) &&
                        scheduleStudent.CheckInTime == null)
                    {
                        scheduleStudent.CheckInTime = DateTime.Now.TimeOfDay;
                    }

                    // Save notes
                    if (notes != null && i < notes.Length)
                    {
                        scheduleStudent.Notes = string.IsNullOrWhiteSpace(notes[i]) ? null : notes[i];
                    }
                }
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Attendance updated successfully!";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error updating attendance: {ex.Message}";
        }

        return RedirectToAction(nameof(ManageAttendance), new { id = scheduleId });
    }

    // POST: SCHEDULES/MarkAllPresent/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllPresent(int id)
    {
        var scheduleStudents = await _context.ScheduleStudents
            .Where(ss => ss.ScheduleId == id && ss.Status == AttendanceStatus.Pending)
            .ToListAsync();

        foreach (var ss in scheduleStudents)
        {
            ss.Status = AttendanceStatus.Present;
            ss.AttendanceDate = DateTime.Today;
            ss.CheckInTime = DateTime.Now.TimeOfDay;
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = $"All students marked as Present!";
        return RedirectToAction(nameof(ManageAttendance), new { id = id });
    }

    // POST: SCHEDULES/MarkAllAbsent/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAbsent(int id)
    {
        var scheduleStudents = await _context.ScheduleStudents
            .Where(ss => ss.ScheduleId == id && ss.Status == AttendanceStatus.Pending)
            .ToListAsync();

        foreach (var ss in scheduleStudents)
        {
            ss.Status = AttendanceStatus.Absent;
            ss.AttendanceDate = DateTime.Today;
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = $"All students marked as Absent!";
        return RedirectToAction(nameof(ManageAttendance), new { id = id });
    }

    private bool ScheduleExists(int id)
    {
        return _context.Schedules.Any(e => e.ScheduleId == id);
    }

    private DateTime GetStartOfWeek(DateTime date)
    {
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return date.AddDays(-diff).Date;
    }

    // POST: SCHEDULES/BulkAction
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkAction(string action, string ids)
    {
        if (string.IsNullOrEmpty(ids))
        {
            TempData["ErrorMessage"] = "No schedules selected.";
            return RedirectToAction(nameof(Index));
        }

        var idList = ids.Split(',').Select(int.Parse).ToList();
        var schedules = await _context.Schedules
            .Include(s => s.Course)
            .Include(s => s.ScheduleStudents)
            .Where(s => idList.Contains(s.ScheduleId))
            .ToListAsync();

        if (!schedules.Any())
        {
            TempData["ErrorMessage"] = "No schedules found.";
            return RedirectToAction(nameof(Index));
        }

        switch (action?.ToLower())
        {
            case "delete":
                foreach (var schedule in schedules)
                {
                    if (schedule.ScheduleStudents != null)
                    {
                        _context.ScheduleStudents.RemoveRange(schedule.ScheduleStudents);
                    }
                    _context.Schedules.Remove(schedule);
                }
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{schedules.Count} schedule(s) deleted successfully.";
                break;

            case "generate":
                int generatedCount = 0;
                foreach (var schedule in schedules.Where(s => s.IsRecurring))
                {
                    // Check if max occurrences reached
                    if (schedule.MaxOccurrences > 0 && schedule.OccurrencesGenerated >= schedule.MaxOccurrences)
                        continue;

                    // Generate one occurrence for each selected recurring schedule
                    var nextStart = schedule.NextOccurrenceDate;
                    if (!nextStart.HasValue)
                        continue;

                    var duration = schedule.EndTime - schedule.StartTime;
                    var nextEnd = nextStart.Value.Add(duration);

                    var newSchedule = new Schedule
                    {
                        CourseId = schedule.CourseId,
                        Title = schedule.Title,
                        StartTime = nextStart.Value,
                        EndTime = nextEnd,
                        Location = schedule.Location,
                        Description = schedule.Description,
                        Instructor = schedule.Instructor,
                        IsRecurring = false,
                        RecurrencePattern = null,
                        OriginalStartDate = schedule.OriginalStartDate ?? schedule.StartTime,
                        LastGeneratedDate = nextStart.Value,
                        OccurrencesGenerated = 0,
                        MaxOccurrences = 0
                    };

                    _context.Schedules.Add(newSchedule);
                    await _context.SaveChangesAsync();

                    // Copy students
                    if (schedule.ScheduleStudents != null && schedule.ScheduleStudents.Any())
                    {
                        foreach (var student in schedule.ScheduleStudents)
                        {
                            var scheduleStudent = new ScheduleStudent
                            {
                                ScheduleId = newSchedule.ScheduleId,
                                StudentId = student.StudentId,
                                Status = AttendanceStatus.Pending
                            };
                            _context.ScheduleStudents.Add(scheduleStudent);
                        }
                        await _context.SaveChangesAsync();
                    }

                    schedule.OccurrencesGenerated++;
                    schedule.LastGeneratedDate = nextStart.Value;
                    generatedCount++;
                }
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Generated {generatedCount} new occurrence(s) for selected recurring schedules.";
                if (generatedCount == 0)
                {
                    TempData["InfoMessage"] = "No occurrences could be generated. Check if max occurrences reached or schedules are not recurring.";
                }
                break;

            default:
                TempData["ErrorMessage"] = "Invalid action.";
                break;
        }

        return RedirectToAction(nameof(Index));
    }
}