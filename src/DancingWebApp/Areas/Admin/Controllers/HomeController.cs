using DancingWebApp.Data;
using DancingWebApp.Data.Enums;
using DancingWebApp.Models.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DancingWebApp.Areas.Admin.Controllers;

// Табло на администратора: обобщена статистика за цялата платформа.
[Area("Admin")]
[Authorize(Roles = AppRoles.Administrator)]
public class HomeController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var roleCounts = await db.Roles
            .Select(r => new { r.Name, Count = db.UserRoles.Count(ur => ur.RoleId == r.Id) })
            .ToDictionaryAsync(r => r.Name!, r => r.Count);

        var byStatus = await db.Enrollments
            .GroupBy(e => e.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Status, g => g.Count);

        var byStyle = await db.DanceStyles
            .Select(s => new StyleStat(
                s.Id,
                s.Name,
                s.Courses.Count(c => c.IsActive),
                s.Courses.SelectMany(c => c.Enrollments).Count(e => e.Status == EnrollmentStatus.Approved)))
            .ToListAsync();

        var newest = await db.Users
            .OrderByDescending(u => u.RegisteredOn)
            .Take(5)
            .Select(u => new AdminUserItem
            {
                Id = u.Id,
                FullName = u.FirstName + " " + u.LastName,
                Email = u.Email ?? "",
                RegisteredOn = u.RegisteredOn,
                Roles = db.UserRoles.Where(ur => ur.UserId == u.Id)
                    .Join(db.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name!)
                    .ToList()
            })
            .ToListAsync();

        return View(new AdminDashboardViewModel
        {
            UserCount = await db.Users.CountAsync(),
            StudentCount = roleCounts.GetValueOrDefault(AppRoles.Student),
            ManagerCount = roleCounts.GetValueOrDefault(AppRoles.SchoolManager),
            AdminCount = roleCounts.GetValueOrDefault(AppRoles.Administrator),
            SchoolCount = await db.DanceSchools.CountAsync(),
            CourseCount = await db.Courses.CountAsync(),
            ActiveCourseCount = await db.Courses.CountAsync(c => c.IsActive),
            SessionCount = await db.CourseSessions.CountAsync(),
            EnrollmentsByStatus = byStatus,
            EnrollmentsByStyle = byStyle
                .OrderByDescending(s => s.ApprovedCount).ThenByDescending(s => s.CourseCount).ThenBy(s => s.Name)
                .ToList(),
            NewestUsers = newest
        });
    }
}
