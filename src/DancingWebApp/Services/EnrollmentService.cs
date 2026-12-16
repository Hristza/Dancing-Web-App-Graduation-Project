using System.Data;
using System.Data.Common;
using DancingWebApp.Data;
using DancingWebApp.Data.Entities;
using DancingWebApp.Data.Enums;
using DancingWebApp.Infrastructure;
using DancingWebApp.Models.Catalog;
using DancingWebApp.Models.Enrollments;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DancingWebApp.Services;

// Бизнес правилата за записване в курс.
//  1. Курсистът подава заявка → статус „Чакаща“.
//  2. Управителят я одобрява (ако има свободно място) или я отказва.
//  3. Курсистът може да отмени чакаща или одобрена заявка и по-късно да се запише отново.
// Местата се заемат само от одобрените заявки.
public interface IEnrollmentService
{
    Task<OperationResult> EnrollAsync(string studentId, int courseId, string? message);
    Task<OperationResult> CancelAsync(string studentId, int courseId);
    Task<OperationResult> ApproveAsync(int courseId, string studentId);
    Task<OperationResult> RejectAsync(int courseId, string studentId);
    Task<EnrollmentStatus?> GetStatusAsync(string studentId, int courseId);
    Task<IReadOnlyList<MyEnrollmentItem>> GetForStudentAsync(string studentId);
    Task<IReadOnlyList<ScheduleEntry>> GetWeeklyScheduleAsync(string studentId);
    Task<IReadOnlyList<EnrollmentRequestItem>> GetRequestsAsync(IReadOnlyCollection<int>? schoolIds, EnrollmentStatus? status = null, int? courseId = null);
}

public class EnrollmentService(ApplicationDbContext db, TimeProvider clock, ILogger<EnrollmentService> logger) : IEnrollmentService
{
    public const int MaxMessageLength = 500;

    public async Task<OperationResult> EnrollAsync(string studentId, int courseId, string? message)
    {
        message = string.IsNullOrWhiteSpace(message) ? null : message.Trim();
        if (message?.Length > MaxMessageLength)
        {
            return OperationResult.Fail($"Съобщението може да е най-много {MaxMessageLength} символа.");
        }

        return await RunSerializableAsync(() => EnrollCoreAsync(studentId, courseId, message));
    }

    private async Task<OperationResult> EnrollCoreAsync(string studentId, int courseId, string? message)
    {
        var course = await db.Courses
            .Where(c => c.Id == courseId)
            .Select(c => new
            {
                c.IsActive,
                c.Capacity,
                Approved = c.Enrollments.Count(e => e.Status == EnrollmentStatus.Approved)
            })
            .FirstOrDefaultAsync();

        if (course is null || !course.IsActive)
        {
            return OperationResult.Fail("Курсът не съществува или не приема записвания.");
        }

        var enrollment = await db.Enrollments.FindAsync(studentId, courseId);
        if (enrollment?.Status == EnrollmentStatus.Pending)
        {
            return OperationResult.Fail("Вече сте подали заявка за този курс. Изчакайте отговор от школата.");
        }
        if (enrollment?.Status == EnrollmentStatus.Approved)
        {
            return OperationResult.Fail("Вече сте записани в този курс.");
        }
        if (course.Approved >= course.Capacity)
        {
            return OperationResult.Fail("Няма свободни места в този курс.");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        if (enrollment is null)
        {
            db.Enrollments.Add(new Enrollment
            {
                StudentId = studentId,
                CourseId = courseId,
                EnrolledOn = now,
                Status = EnrollmentStatus.Pending,
                Message = message
            });
        }
        else
        {
            // Повторна заявка след отказ или отмяна: използва се същият ред.
            enrollment.Status = EnrollmentStatus.Pending;
            enrollment.EnrolledOn = now;
            enrollment.StatusChangedOn = null;
            enrollment.Message = message;
        }

        return OperationResult.Ok();
    }

    public async Task<OperationResult> CancelAsync(string studentId, int courseId)
    {
        var enrollment = await db.Enrollments.FindAsync(studentId, courseId);
        if (enrollment is null || enrollment.Status is not (EnrollmentStatus.Pending or EnrollmentStatus.Approved))
        {
            return OperationResult.Fail("Няма активна заявка за този курс.");
        }

        enrollment.Status = EnrollmentStatus.Cancelled;
        enrollment.StatusChangedOn = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public Task<OperationResult> ApproveAsync(int courseId, string studentId) =>
        RunSerializableAsync(() => ApproveCoreAsync(courseId, studentId));

    private async Task<OperationResult> ApproveCoreAsync(int courseId, string studentId)
    {
        var enrollment = await db.Enrollments.FindAsync(studentId, courseId);
        if (enrollment is null || enrollment.Status != EnrollmentStatus.Pending)
        {
            return OperationResult.Fail("Само чакаща заявка може да бъде одобрена.");
        }

        var course = await db.Courses
            .Where(c => c.Id == courseId)
            .Select(c => new
            {
                c.Capacity,
                Approved = c.Enrollments.Count(e => e.Status == EnrollmentStatus.Approved)
            })
            .FirstAsync();

        if (course.Approved >= course.Capacity)
        {
            return OperationResult.Fail("Курсът е пълен. Увеличете броя места или откажете заявката.");
        }

        enrollment.Status = EnrollmentStatus.Approved;
        enrollment.StatusChangedOn = clock.GetUtcNow().UtcDateTime;
        return OperationResult.Ok();
    }

    public async Task<OperationResult> RejectAsync(int courseId, string studentId)
    {
        var enrollment = await db.Enrollments.FindAsync(studentId, courseId);
        if (enrollment is null || enrollment.Status is not (EnrollmentStatus.Pending or EnrollmentStatus.Approved))
        {
            return OperationResult.Fail("Само чакаща или одобрена заявка може да бъде отказана.");
        }

        enrollment.Status = EnrollmentStatus.Rejected;
        enrollment.StatusChangedOn = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<EnrollmentStatus?> GetStatusAsync(string studentId, int courseId) =>
        await db.Enrollments.AsNoTracking()
            .Where(e => e.StudentId == studentId && e.CourseId == courseId)
            .Select(e => (EnrollmentStatus?)e.Status)
            .FirstOrDefaultAsync();

    public async Task<IReadOnlyList<MyEnrollmentItem>> GetForStudentAsync(string studentId)
    {
        var items = await db.Enrollments.AsNoTracking()
            .Where(e => e.StudentId == studentId)
            .OrderBy(e => e.Status)
            .ThenByDescending(e => e.EnrolledOn)
            .Select(e => new MyEnrollmentItem
            {
                CourseId = e.CourseId,
                CourseTitle = e.Course.Title,
                CourseIsActive = e.Course.IsActive,
                SchoolId = e.Course.DanceSchoolId,
                SchoolName = e.Course.DanceSchool.Name,
                City = e.Course.DanceSchool.City,
                Address = e.Course.DanceSchool.Address,
                StyleId = e.Course.DanceStyleId,
                StyleName = e.Course.DanceStyle.Name,
                Level = e.Course.Level,
                InstructorName = e.Course.Instructor.FirstName + " " + e.Course.Instructor.LastName,
                MonthlyPrice = e.Course.MonthlyPrice,
                Status = e.Status,
                EnrolledOn = e.EnrolledOn,
                StatusChangedOn = e.StatusChangedOn,
                Message = e.Message,
                Sessions = e.Course.Sessions
                    .Select(s => new SessionItem(s.DayOfWeek, s.StartTime, s.EndTime))
                    .ToList()
            })
            .ToListAsync();

        foreach (var item in items)
        {
            item.Sessions = item.Sessions
                .OrderBy(s => Display.DayOrder(s.DayOfWeek))
                .ThenBy(s => s.StartTime)
                .ToList();
        }
        return items;
    }

    public async Task<IReadOnlyList<ScheduleEntry>> GetWeeklyScheduleAsync(string studentId)
    {
        var entries = await db.CourseSessions.AsNoTracking()
            .Where(s => s.Course.IsActive && s.Course.Enrollments.Any(e =>
                e.StudentId == studentId && e.Status == EnrollmentStatus.Approved))
            .Select(s => new ScheduleEntry(
                s.DayOfWeek,
                s.StartTime,
                s.EndTime,
                s.CourseId,
                s.Course.Title,
                s.Course.DanceSchool.Name,
                s.Course.DanceSchool.Address,
                s.Course.DanceStyleId,
                s.Course.DanceStyle.Name))
            .ToListAsync();

        return entries
            .OrderBy(e => Display.DayOrder(e.DayOfWeek))
            .ThenBy(e => e.StartTime)
            .ToList();
    }

    public async Task<IReadOnlyList<EnrollmentRequestItem>> GetRequestsAsync(
        IReadOnlyCollection<int>? schoolIds, EnrollmentStatus? status = null, int? courseId = null)
    {
        var query = db.Enrollments.AsNoTracking();
        if (schoolIds is not null)
        {
            query = query.Where(e => schoolIds.Contains(e.Course.DanceSchoolId));
        }
        if (status.HasValue)
        {
            query = query.Where(e => e.Status == status.Value);
        }
        if (courseId.HasValue)
        {
            query = query.Where(e => e.CourseId == courseId.Value);
        }

        return await query
            // Първо чакащите заявки, най-старите най-отгоре – за да се обработят поред.
            .OrderBy(e => e.Status)
            .ThenBy(e => e.EnrolledOn)
            .Select(e => new EnrollmentRequestItem
            {
                StudentId = e.StudentId,
                StudentName = e.Student.FirstName + " " + e.Student.LastName,
                StudentEmail = e.Student.Email ?? "",
                StudentPhone = e.Student.PhoneNumber,
                CourseId = e.CourseId,
                CourseTitle = e.Course.Title,
                SchoolId = e.Course.DanceSchoolId,
                SchoolName = e.Course.DanceSchool.Name,
                Capacity = e.Course.Capacity,
                ApprovedCount = e.Course.Enrollments.Count(x => x.Status == EnrollmentStatus.Approved),
                Status = e.Status,
                EnrolledOn = e.EnrolledOn,
                StatusChangedOn = e.StatusChangedOn,
                Message = e.Message
            })
            .ToListAsync();
    }

    // Проверката „има ли свободно място“ и записът се изпълняват в една транзакция,
    // за да не се одобрят едновременно повече курсисти от местата в курса.
    private const int MaxAttempts = 3;

    // Записването и одобряването проверяват свободните места и пишат в една сериализуема
    // транзакция, за да не се препълни курсът. Ако две заявки се изпълнят едновременно
    // (напр. двоен клик), базата отказва едната (deadlock или дублиран ключ). Тогава промените
    // се отхвърлят и операцията се повтаря отначало – при повторението проверките вече виждат
    // записаното от другата заявка и връщат точното съобщение („Вече сте подали заявка…“).
    private async Task<OperationResult> RunSerializableAsync(Func<Task<OperationResult>> action)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var result = await action();
                if (result.Succeeded)
                {
                    await db.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                return result;
            }
            catch (Exception ex) when (IsConcurrencyConflict(ex))
            {
                db.ChangeTracker.Clear();
                logger.LogWarning(ex, "Едновременна промяна на записване беше отхвърлена от базата данни (опит {Attempt}).", attempt);
                if (attempt == MaxAttempts)
                {
                    return OperationResult.Fail("В същия момент се обработваше друга заявка за този курс. Опреснете страницата и опитайте отново.");
                }
                await Task.Delay(Random.Shared.Next(20, 100));
            }
        }
    }

    // SQL Server доставчикът обвива временните грешки в InvalidOperationException,
    // затова се проверява цялата верига от вътрешни изключения.
    private static bool IsConcurrencyConflict(Exception? ex)
    {
        for (; ex is not null; ex = ex.InnerException)
        {
            switch (ex)
            {
                case SqlException { Number: 1205 }:                     // SQL Server: deadlock
                case SqliteException { SqliteErrorCode: 5 or 6 }:       // SQLite: BUSY / LOCKED
                    return true;
                case DbUpdateException when ex.InnerException is not DbException:
                    return true;                                        // напр. DbUpdateConcurrencyException
                case DbUpdateException:
                    // Дублиран ключ при едновременно добавяне на една и съща заявка.
                    if (ex.InnerException is SqlException { Number: 2627 or 2601 }
                        || ex.InnerException is SqliteException { SqliteErrorCode: 19 })
                    {
                        return true;
                    }
                    break;
            }
        }
        return false;
    }
}
