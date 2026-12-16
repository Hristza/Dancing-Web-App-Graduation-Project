using DancingWebApp.Data;
using DancingWebApp.Data.Entities;
using DancingWebApp.Data.Enums;
using DancingWebApp.Infrastructure;
using DancingWebApp.Models.Admin;
using DancingWebApp.Models.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DancingWebApp.Areas.Admin.Controllers;

// Управление на потребителите: търсене, смяна на роля, блокиране и отблокиране.
[Area("Admin")]
[Authorize(Roles = AppRoles.Administrator)]
public class UsersController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    ILogger<UsersController> logger) : Controller
{
    private const int PageSize = 15;

    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? role, int page = 1)
    {
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim().ToLower();
            query = query.Where(u =>
                u.Email!.ToLower().Contains(text) ||
                (u.FirstName + " " + u.LastName).ToLower().Contains(text));
        }
        if (!string.IsNullOrWhiteSpace(role) && AppRoles.All.Contains(role))
        {
            query = query.Where(u => db.UserRoles.Any(ur =>
                ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == role)));
        }
        else
        {
            role = null;
        }

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var rows = await query
            .OrderByDescending(u => u.RegisteredOn).ThenBy(u => u.Email)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(u => new
            {
                u.Id,
                FullName = u.FirstName + " " + u.LastName,
                u.Email,
                u.PhoneNumber,
                u.RegisteredOn,
                u.LockoutEnd,
                Roles = db.UserRoles.Where(ur => ur.UserId == u.Id)
                    .Join(db.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name!)
                    .ToList(),
                ManagedSchoolCount = u.ManagedSchools.Count,
                ActiveEnrollmentCount = u.Enrollments.Count(e =>
                    e.Status == EnrollmentStatus.Approved || e.Status == EnrollmentStatus.Pending)
            })
            .ToListAsync();

        var now = DateTimeOffset.UtcNow;
        var users = rows.Select(u => new AdminUserItem
        {
            Id = u.Id,
            FullName = u.FullName,
            Email = u.Email ?? "",
            Phone = u.PhoneNumber,
            RegisteredOn = u.RegisteredOn,
            Roles = u.Roles,
            IsLocked = u.LockoutEnd.HasValue && u.LockoutEnd.Value > now,
            ManagedSchoolCount = u.ManagedSchoolCount,
            ActiveEnrollmentCount = u.ActiveEnrollmentCount
        }).ToList();

        return View(new UserIndexViewModel
        {
            Search = search,
            Role = role,
            CurrentUserId = User.GetUserId() ?? "",
            Users = new PagedResult<AdminUserItem> { Items = users, TotalCount = total, Page = page, PageSize = PageSize }
        });
    }

    // Всеки потребител има една роля. При смяна старата роля се премахва.
    [HttpPost]
    public async Task<IActionResult> ChangeRole(string id, string role, string? returnUrl)
    {
        if (!AppRoles.All.Contains(role))
        {
            TempData.Error("Невалидна роля.");
            return BackTo(returnUrl);
        }
        if (id == User.GetUserId())
        {
            TempData.Error("Не можете да промените собствената си роля.");
            return BackTo(returnUrl);
        }

        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var current = await userManager.GetRolesAsync(user);
        if (current.Count == 1 && current[0] == role)
        {
            return BackTo(returnUrl);
        }
        if (role != AppRoles.SchoolManager && await db.DanceSchools.AnyAsync(s => s.ManagerId == id))
        {
            TempData.Error($"{user.FullName} управлява школи. Първо ги прехвърлете на друг управител.");
            return BackTo(returnUrl);
        }

        var removed = await userManager.RemoveFromRolesAsync(user, current);
        var added = removed.Succeeded ? await userManager.AddToRoleAsync(user, role) : removed;
        if (!added.Succeeded)
        {
            TempData.Error(string.Join(" ", added.Errors.Select(e => e.Description)));
            return BackTo(returnUrl);
        }

        // Новата роля влиза в сила при следващата проверка на сесията (до 1 минута).
        await userManager.UpdateSecurityStampAsync(user);
        logger.LogInformation("Ролята на потребител {UserId} е сменена на {Role}.", user.Id, role);
        TempData.Success($"{user.FullName} вече е с роля „{AppRoles.DisplayName(role)}“.");
        return BackTo(returnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Lock(string id, string? returnUrl)
    {
        if (id == User.GetUserId())
        {
            TempData.Error("Не можете да блокирате собствения си профил.");
            return BackTo(returnUrl);
        }
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        await userManager.SetLockoutEnabledAsync(user, true);
        await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
        // Прекратява активните сесии на потребителя.
        await userManager.UpdateSecurityStampAsync(user);
        logger.LogInformation("Потребител {UserId} е блокиран.", user.Id);
        TempData.Success($"Профилът на {user.FullName} е блокиран.");
        return BackTo(returnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Unlock(string id, string? returnUrl)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        await userManager.SetLockoutEndDateAsync(user, null);
        await userManager.ResetAccessFailedCountAsync(user);
        logger.LogInformation("Потребител {UserId} е отблокиран.", user.Id);
        TempData.Success($"Профилът на {user.FullName} е отблокиран.");
        return BackTo(returnUrl);
    }

    private IActionResult BackTo(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
}
