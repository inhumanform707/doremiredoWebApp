using doremiredoWebApp.Models;
using Microsoft.EntityFrameworkCore;

namespace doremiredoWebApp.Data;

public class DoremiredoDbContext : DbContext
{
    public DoremiredoDbContext(DbContextOptions<DoremiredoDbContext> options)
            : base(options)
    {
    }

    // DbSets for all entities
    public DbSet<Student> Students { get; set; }
    public DbSet<Course> Courses { get; set; }
    public DbSet<Enrollment> Enrollments { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<Vendor> Vendors { get; set; }
    public DbSet<Expense> Expenses { get; set; }
    public DbSet<Schedule> Schedules { get; set; }
    public DbSet<ScheduleStudent> ScheduleStudents { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Decimal precision for all decimal properties
        modelBuilder.Entity<Course>()
            .Property(c => c.Price)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Payment>()
            .Property(p => p.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Expense>()
            .Property(e => e.Amount)
            .HasPrecision(18, 2);

        // Student - Enrollment relationship
        modelBuilder.Entity<Enrollment>()
            .HasOne(e => e.Student)
            .WithMany(s => s.Enrollments)
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Course - Enrollment relationship
        modelBuilder.Entity<Enrollment>()
            .HasOne(e => e.Course)
            .WithMany(c => c.Enrollments)
            .HasForeignKey(e => e.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        // Student - Payment relationship
        modelBuilder.Entity<Payment>()
            .HasOne(p => p.Student)
            .WithMany(s => s.Payments)
            .HasForeignKey(p => p.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Course - Payment relationship
        modelBuilder.Entity<Payment>()
            .HasOne(p => p.Course)
            .WithMany()
            .HasForeignKey(p => p.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        // Vendor - Expense relationship
        modelBuilder.Entity<Expense>()
            .HasOne(e => e.Vendor)
            .WithMany(v => v.Expenses)
            .HasForeignKey(e => e.VendorId)
            .OnDelete(DeleteBehavior.Restrict);

        // Course - Schedule relationship
        modelBuilder.Entity<Schedule>()
            .HasOne(s => s.Course)
            .WithMany(c => c.Schedules)
            .HasForeignKey(s => s.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        // Schedule - ScheduleStudent relationship
        modelBuilder.Entity<ScheduleStudent>()
            .HasOne(ss => ss.Schedule)
            .WithMany(s => s.ScheduleStudents)
            .HasForeignKey(ss => ss.ScheduleId)
            .OnDelete(DeleteBehavior.Cascade);

        // ============================================================
        // FIXED: Student - ScheduleStudent relationship
        // Added .WithMany(s => s.ScheduleStudents) to prevent
        // the shadow property 'StudentId1' from being created
        // ============================================================
        modelBuilder.Entity<ScheduleStudent>()
            .HasOne(ss => ss.Student)
            .WithMany(s => s.ScheduleStudents)  // <-- FIXED: was .WithMany()
            .HasForeignKey(ss => ss.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Unique constraint to prevent duplicate student per schedule
        modelBuilder.Entity<ScheduleStudent>()
            .HasIndex(ss => new { ss.ScheduleId, ss.StudentId })
            .IsUnique();

        // ============================================================
        // REMOVED: Unique constraint on Student.Email
        // Reason: Family members can share the same email address
        // ============================================================
        // modelBuilder.Entity<Student>()
        //     .HasIndex(s => s.Email)
        //     .IsUnique();

        // Vendor name remains unique
        modelBuilder.Entity<Vendor>()
            .HasIndex(v => v.Name)
            .IsUnique();
    }
}