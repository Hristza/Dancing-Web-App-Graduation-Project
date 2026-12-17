using System.Security.Claims;
using DancingWebApp.Data;
using DancingWebApp.Data.Enums;
using DancingWebApp.Models.Manage;
using Microsoft.EntityFrameworkCore;

namespace DancingWebApp.Services;

// Права и правила при управлението на школи, инструктори, курсове и стилове.
// Администраторът управлява всички школи, а управителят – само своите.
public interface ISchoolService
{
    Task<bool> CanManageSchoolAsync(ClaimsPrincipal user, int schoolId);
    Task<IReadOnlyList<int>?> GetManagedSchoolIdsAsync(ClaimsPrincipal user);
    Task<IReadOnlyList<ManagedSchoolItem>> GetManagedSchoolsAsync(ClaimsPrincipal user);
    Task<int?> GetSchoolIdOfCourseAsync(int courseId);
    Task<int?> GetSchoolIdOfInstructorAsync(int instructorId);
    Task<int?> GetSchoolIdOfSessionAsync(int sessionId);
    Task<OperationResult> ValidateCourseAsync(int schoolId, int instructorId, int styleId, int capacity, int? courseId);
    Task<OperationResult> DeleteSchoolAsync(int schoolId);
    Task<OperationResult> DeleteInstructorAsync(int instructorId);
    Task<OperationResult> DeleteCourseAsync(int courseId);
    Task<OperationResult> DeleteStyleAsync(int styleId);
}

public class SchoolService(ApplicationDbContext db) : ISchoolService
{
    public async Task<bool> CanManageSchoolAsync(ClaimsPrincipal user, int schoolId)
    {
        if (user.IsInRole(AppRoles.Administrator))
        {
            return await db.DanceSchools.AnyAsync(s => s.Id == schoolId);
        }
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return userId is not null
               && user.IsInRole(AppRoles.SchoolManager)
               && await db.DanceSchools.AnyAsync(s => s.Id == schoolId && s.ManagerId == userId);
    }

    // null означава „всички школи“ (администратор).
    public async Task<IReadOnlyList<int>?> GetManagedSchoolIdsAsync(ClaimsPrincipal user)
    {
        if (user.IsInRole(AppRoles.Administrator))
        {
            return null;
        }
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null || !user.IsInRole(AppRoles.SchoolManager))
        {
            return [];
        }
        return await db.DanceSchools.Where(s => s.ManagerId == userId).Select(s => s.Id).ToListAsync();
    }

    public async Task<IReadOnlyList<ManagedSchoolItem>> GetManagedSchoolsAsync(ClaimsPrincipal user)
    {
        var ids = await GetManagedSchoolIdsAsync(user);
        var query = db.DanceSchools.AsNoTracking();
        if (ids is not null)
        {
            query = query.Where(s => ids.Contains(s.Id));
        }

        return await query
            .OrderBy(s => s.Name)
            .Select(s => new ManagedSchoolItem
            {
                Id = s.Id,
                Name = s.Name,
                City = s.City,
                LogoUrl = s.LogoUrl,
                ManagerName = s.Manager.FirstName + " " + s.Manager.LastName,
                ManagerEmail = s.Manager.Email ?? "",
                CourseCount = s.Courses.Count,
                ActiveCourseCount = s.Courses.Count(c => c.IsActive),
                InstructorCount = s.Instructors.Count,
                PendingCount = s.Courses.SelectMany(c => c.Enrollments).Count(e => e.Status == EnrollmentStatus.Pending),
                ApprovedCount = s.Courses.SelectMany(c => c.Enrollments).Count(e => e.Status == EnrollmentStatus.Approved)
            })
            .ToListAsync();
    }

    public async Task<int?> GetSchoolIdOfCourseAsync(int courseId) =>
        await db.Courses.Where(c => c.Id == courseId).Select(c => (int?)c.DanceSchoolId).FirstOrDefaultAsync();

    public async Task<int?> GetSchoolIdOfInstructorAsync(int instructorId) =>
        await db.Instructors.Where(i => i.Id == instructorId).Select(i => (int?)i.DanceSchoolId).FirstOrDefaultAsync();

    public async Task<int?> GetSchoolIdOfSessionAsync(int sessionId) =>
        await db.CourseSessions.Where(s => s.Id == sessionId).Select(s => (int?)s.Course.DanceSchoolId).FirstOrDefaultAsync();

    public async Task<OperationResult> ValidateCourseAsync(int schoolId, int instructorId, int styleId, int capacity, int? courseId)
    {
        if (!await db.Instructors.AnyAsync(i => i.Id == instructorId && i.DanceSchoolId == schoolId))
        {
            return OperationResult.Fail("Изберете инструктор от тази школа.");
        }
        if (!await db.DanceStyles.AnyAsync(s => s.Id == styleId))
        {
            return OperationResult.Fail("Изберете съществуващ танцов стил.");
        }
        if (courseId.HasValue)
        {
            var approved = await db.Enrollments.CountAsync(e =>
                e.CourseId == courseId.Value && e.Status == EnrollmentStatus.Approved);
            if (capacity < approved)
            {
                return OperationResult.Fail($"В курса вече има {approved} одобрени курсисти. Местата не могат да са по-малко.");
            }
        }
        return OperationResult.Ok();
    }

    // Изтриването на школа премахва и нейните курсове, график, записвания и инструктори.
    public async Task<OperationResult> DeleteSchoolAsync(int schoolId)
    {
        var school = await db.DanceSchools
            .Include(s => s.Courses).ThenInclude(c => c.Sessions)
            .Include(s => s.Courses).ThenInclude(c => c.Enrollments)
            .Include(s => s.Instructors)
            .FirstOrDefaultAsync(s => s.Id == schoolId);
        if (school is null)
        {
            return OperationResult.Fail("Школата не съществува.");
        }

        // Първо курсовете (те сочат към инструкторите), после инструкторите и самата школа.
        // Двете стъпки са в една транзакция: или се изтрива всичко, или нищо.
        await using var transaction = await db.Database.BeginTransactionAsync();
        db.Courses.RemoveRange(school.Courses);
        await db.SaveChangesAsync();
        db.Instructors.RemoveRange(school.Instructors);
        db.DanceSchools.Remove(school);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteInstructorAsync(int instructorId)
    {
        var instructor = await db.Instructors.FindAsync(instructorId);
        if (instructor is null)
        {
            return OperationResult.Fail("Инструкторът не съществува.");
        }
        var courseCount = await db.Courses.CountAsync(c => c.InstructorId == instructorId);
        if (courseCount > 0)
        {
            return OperationResult.Fail(
                $"Инструкторът води {courseCount} курс(а). Първо изберете друг инструктор за тях или ги изтрийте.");
        }
        db.Instructors.Remove(instructor);
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteCourseAsync(int courseId)
    {
        var course = await db.Courses.FindAsync(courseId);
        if (course is null)
        {
            return OperationResult.Fail("Курсът не съществува.");
        }
        // Графикът и записванията се изтриват каскадно от базата данни.
        db.Courses.Remove(course);
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteStyleAsync(int styleId)
    {
        var style = await db.DanceStyles.FindAsync(styleId);
        if (style is null)
        {
            return OperationResult.Fail("Стилът не съществува.");
        }
        var courseCount = await db.Courses.CountAsync(c => c.DanceStyleId == styleId);
        if (courseCount > 0)
        {
            return OperationResult.Fail($"Стилът се използва в {courseCount} курс(а) и не може да бъде изтрит.");
        }
        db.DanceStyles.Remove(style);
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }
}
