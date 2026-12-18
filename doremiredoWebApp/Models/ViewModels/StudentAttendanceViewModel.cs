using doremiredoWebApp.Models;
using doremiredoWebApp.Enums;

namespace doremiredoWebApp.Models.ViewModels
{
    public class StudentAttendanceViewModel
    {
        public int StudentId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public List<ScheduleStudent> ScheduleStudents { get; set; } = new();
        public int TotalClasses { get; set; }
        public int PresentCount { get; set; }
        public int AbsentCount { get; set; }
        public int LateCount { get; set; }
        public int ExcusedCount { get; set; }
        public int PendingCount { get; set; }
        public int AttendancePercentage { get; set; }
    }
}