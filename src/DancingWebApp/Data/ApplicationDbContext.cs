using DancingWebApp.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DancingWebApp.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<DanceSchool> DanceSchools => Set<DanceSchool>();
    public DbSet<DanceStyle> DanceStyles => Set<DanceStyle>();
    public DbSet<Instructor> Instructors => Set<Instructor>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseSession> CourseSessions => Set<CourseSession>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Един курсист може да се запише в един курс само веднъж.
        builder.Entity<Enrollment>().HasKey(e => new { e.StudentId, e.CourseId });
        // Бързо преброяване на одобрените курсисти в курс.
        builder.Entity<Enrollment>().HasIndex(e => new { e.CourseId, e.Status });

        builder.Entity<Course>().Property(c => c.MonthlyPrice).HasPrecision(10, 2);
        builder.Entity<Course>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_Courses_Capacity", "Capacity >= 1 AND Capacity <= 200");
            t.HasCheckConstraint("CK_Courses_MonthlyPrice", "MonthlyPrice >= 0");
        });

        // Занятието трябва да завършва след като е започнало.
        builder.Entity<CourseSession>().ToTable(t =>
            t.HasCheckConstraint("CK_CourseSessions_Time", "EndTime > StartTime"));

        builder.Entity<DanceStyle>().HasIndex(s => s.Name).IsUnique();
        builder.Entity<DanceSchool>().HasIndex(s => s.City);

        // Изтриването на школа премахва инструкторите и курсовете ѝ.
        // Курсът НЕ се трие каскадно от инструктор или стил: SQL Server не позволява
        // няколко каскадни пътя до една таблица, а и така няма случайна загуба на данни.
        builder.Entity<Course>().HasOne(c => c.Instructor).WithMany(i => i.Courses)
            .HasForeignKey(c => c.InstructorId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Course>().HasOne(c => c.DanceStyle).WithMany(s => s.Courses)
            .HasForeignKey(c => c.DanceStyleId).OnDelete(DeleteBehavior.Restrict);

        // Управител на школа не може да бъде изтрит, преди школата да се прехвърли.
        builder.Entity<DanceSchool>().HasOne(s => s.Manager).WithMany(u => u.ManagedSchools)
            .HasForeignKey(s => s.ManagerId).OnDelete(DeleteBehavior.Restrict);

        // SQLite (използва се за тестове и демонстрация без SQL Server) не може да сортира
        // и сравнява decimal в заявките, затова там цената се пази като число с плаваща запетая.
        if (Database.IsSqlite())
        {
            builder.Entity<Course>().Property(c => c.MonthlyPrice).HasConversion<double>();
        }

        builder.Entity<IdentityRole>().HasData(
            new IdentityRole { Id = "a1f0c3e2-0001-4000-8000-000000000001", Name = AppRoles.Administrator, NormalizedName = "ADMINISTRATOR", ConcurrencyStamp = "role-admin" },
            new IdentityRole { Id = "a1f0c3e2-0002-4000-8000-000000000002", Name = AppRoles.SchoolManager, NormalizedName = "SCHOOLMANAGER", ConcurrencyStamp = "role-manager" },
            new IdentityRole { Id = "a1f0c3e2-0003-4000-8000-000000000003", Name = AppRoles.Student, NormalizedName = "STUDENT", ConcurrencyStamp = "role-student" });

        builder.Entity<DanceStyle>().HasData(
            new DanceStyle { Id = 1, Name = "Салса", Description = "Латино танц по двойки с кубински корени." },
            new DanceStyle { Id = 2, Name = "Бачата", Description = "Латино танц по двойки от Доминиканската република." },
            new DanceStyle { Id = 3, Name = "Хип-хоп", Description = "Уличен танцов стил, свързан с хип-хоп културата." },
            new DanceStyle { Id = 4, Name = "Класически балет", Description = "Основата на сценичния танц с прецизна техника." },
            new DanceStyle { Id = 5, Name = "Съвременен танц", Description = "Свободен стил, който съчетава различни техники." },
            new DanceStyle { Id = 6, Name = "Български народни танци", Description = "Хора и ръченици от фолклорните области на България." },
            new DanceStyle { Id = 7, Name = "Спортни танци", Description = "Стандартни и латиноамерикански танци за състезания." });
    }
}
