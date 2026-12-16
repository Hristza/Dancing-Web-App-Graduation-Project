using DancingWebApp.Data;
using DancingWebApp.Data.Entities;
using DancingWebApp.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DancingWebApp.Services;

// Правила за седмичния график на курсовете:
//  - занятието продължава между 30 минути и 4 часа;
//  - занятията на един курс не се застъпват;
//  - един инструктор не може да води два курса по едно и също време.
public interface IScheduleService
{
    Task<OperationResult> AddSessionAsync(int courseId, DayOfWeek day, TimeOnly start, TimeOnly end);
    Task<OperationResult> DeleteSessionAsync(int sessionId);
    Task<OperationResult> CheckInstructorAvailabilityAsync(int instructorId, int courseId);
}

public class ScheduleService(ApplicationDbContext db) : IScheduleService
{
    public static readonly TimeSpan MinDuration = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(4);

    public static OperationResult ValidateTimes(TimeOnly start, TimeOnly end)
    {
        if (end <= start)
        {
            return OperationResult.Fail("Краят на занятието трябва да е след началото.");
        }
        var duration = end - start;
        if (duration < MinDuration)
        {
            return OperationResult.Fail("Занятието трябва да продължава поне 30 минути.");
        }
        if (duration > MaxDuration)
        {
            return OperationResult.Fail("Занятието може да продължава най-много 4 часа.");
        }
        return OperationResult.Ok();
    }

    // Два интервала се застъпват, ако всеки започва преди другият да е свършил.
    public static bool Overlaps(TimeOnly startA, TimeOnly endA, TimeOnly startB, TimeOnly endB) =>
        startA < endB && startB < endA;

    public async Task<OperationResult> AddSessionAsync(int courseId, DayOfWeek day, TimeOnly start, TimeOnly end)
    {
        var timeCheck = ValidateTimes(start, end);
        if (!timeCheck.Succeeded)
        {
            return timeCheck;
        }

        var course = await db.Courses.AsNoTracking()
            .Where(c => c.Id == courseId)
            .Select(c => new { c.Id, c.InstructorId })
            .FirstOrDefaultAsync();
        if (course is null)
        {
            return OperationResult.Fail("Курсът не съществува.");
        }

        var sameDay = await db.CourseSessions.AsNoTracking()
            .Where(s => s.DayOfWeek == day &&
                        (s.CourseId == courseId || (s.Course.InstructorId == course.InstructorId && s.Course.IsActive)))
            .Select(s => new { s.CourseId, s.StartTime, s.EndTime, s.Course.Title })
            .ToListAsync();

        var conflict = sameDay.FirstOrDefault(s => Overlaps(start, end, s.StartTime, s.EndTime));
        if (conflict is not null)
        {
            var when = DescribeSlot(day, conflict.StartTime, conflict.EndTime);
            return conflict.CourseId == courseId
                ? OperationResult.Fail($"Занятието се застъпва с друго занятие на курса ({when}).")
                : OperationResult.Fail($"Инструкторът вече води „{conflict.Title}“ по това време ({when}).");
        }

        db.CourseSessions.Add(new CourseSession
        {
            CourseId = courseId,
            DayOfWeek = day,
            StartTime = start,
            EndTime = end
        });
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteSessionAsync(int sessionId)
    {
        var session = await db.CourseSessions.FindAsync(sessionId);
        if (session is null)
        {
            return OperationResult.Fail("Занятието не съществува.");
        }
        db.CourseSessions.Remove(session);
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    // При смяна на инструктора на курс се проверява дали новият инструктор е свободен
    // по време на всички занятия на курса.
    public async Task<OperationResult> CheckInstructorAvailabilityAsync(int instructorId, int courseId)
    {
        var courseSessions = await db.CourseSessions.AsNoTracking()
            .Where(s => s.CourseId == courseId)
            .Select(s => new { s.DayOfWeek, s.StartTime, s.EndTime })
            .ToListAsync();
        if (courseSessions.Count == 0)
        {
            return OperationResult.Ok();
        }

        var otherSessions = await db.CourseSessions.AsNoTracking()
            .Where(s => s.CourseId != courseId && s.Course.InstructorId == instructorId && s.Course.IsActive)
            .Select(s => new { s.DayOfWeek, s.StartTime, s.EndTime, s.Course.Title })
            .ToListAsync();

        foreach (var mine in courseSessions)
        {
            var conflict = otherSessions.FirstOrDefault(o =>
                o.DayOfWeek == mine.DayOfWeek && Overlaps(mine.StartTime, mine.EndTime, o.StartTime, o.EndTime));
            if (conflict is not null)
            {
                return OperationResult.Fail(
                    $"Инструкторът вече води „{conflict.Title}“ по същото време " +
                    $"({DescribeSlot(conflict.DayOfWeek, conflict.StartTime, conflict.EndTime)}).");
            }
        }
        return OperationResult.Ok();
    }

    private static string DescribeSlot(DayOfWeek day, TimeOnly start, TimeOnly end) =>
        $"{Display.DayName(day).ToLower(Display.Culture)}, {Display.TimeRange(start, end)}";
}
