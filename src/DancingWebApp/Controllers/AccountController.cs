using DancingWebApp.Data;
using DancingWebApp.Data.Entities;
using DancingWebApp.Data.Enums;
using DancingWebApp.Infrastructure;
using DancingWebApp.Models.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace DancingWebApp.Controllers;

// Регистрация, вход, изход, профил и смяна на парола.
public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ApplicationDbContext db,
    TimeProvider clock,
    ILogger<AccountController> logger) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(returnUrl);
        }
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.FindByEmailAsync(model.Email.Trim());
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Грешен имейл или парола.");
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            logger.LogInformation("Потребител {UserId} влезе в системата.", user.Id);
            return RedirectToLocal(model.ReturnUrl);
        }

        if (result.IsLockedOut)
        {
            var blockedByAdmin = user.LockoutEnd > clock.GetUtcNow().AddYears(1);
            ModelState.AddModelError(string.Empty, blockedByAdmin
                ? "Профилът е блокиран от администратор."
                : "Профилът е временно заключен заради много грешни опити. Опитайте отново след 10 минути.");
        }
        else
        {
            ModelState.AddModelError(string.Empty, "Грешен имейл или парола.");
        }
        return View(model);
    }

    [HttpGet]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(returnUrl);
        }
        return View(new RegisterViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!model.AcceptPrivacy)
        {
            ModelState.AddModelError(nameof(model.AcceptPrivacy), "Трябва да приемете политиката за поверителност.");
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim(),
            RegisteredOn = clock.GetUtcNow().UtcDateTime
        };

        var created = await userManager.CreateAsync(user, model.Password);
        if (!created.Succeeded)
        {
            foreach (var error in created.Errors)
            {
                // Грешката за зает потребителски код дублира тази за зает имейл (кодът е имейлът).
                if (error.Code == nameof(IdentityErrorDescriber.DuplicateUserName))
                {
                    continue;
                }
                var key = error.Code.Contains("Password", StringComparison.Ordinal) ? nameof(model.Password)
                    : error.Code.Contains("Email", StringComparison.Ordinal) ? nameof(model.Email)
                    : string.Empty;
                ModelState.AddModelError(key, error.Description);
            }
            return View(model);
        }

        // Всеки нов потребител е курсист. Роля „Управител“ се дава от администратор.
        await userManager.AddToRoleAsync(user, AppRoles.Student);
        await signInManager.SignInAsync(user, isPersistent: false);
        logger.LogInformation("Регистриран е нов потребител {UserId}.", user.Id);

        TempData.Success($"Добре дошли в DanceHub, {user.FirstName}! Профилът ви е създаден.");
        return string.IsNullOrEmpty(model.ReturnUrl) || !Url.IsLocalUrl(model.ReturnUrl)
            ? RedirectToAction("Index", "Courses")
            : LocalRedirect(model.ReturnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        TempData.Success("Излязохте от профила си.");
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }
        return View(await BuildProfileAsync(user, null));
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }
        if (!ModelState.IsValid)
        {
            return View(await BuildProfileAsync(user, model));
        }

        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim();

        var updated = await userManager.UpdateAsync(user);
        if (!updated.Succeeded)
        {
            foreach (var error in updated.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(await BuildProfileAsync(user, model));
        }

        // Обновява името в бисквитката за вход (показва се в менюто).
        await signInManager.RefreshSignInAsync(user);
        TempData.Success("Профилът е обновен.");
        return RedirectToAction(nameof(Profile));
    }

    [Authorize]
    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [Authorize]
    [HttpPost]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var result = await userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                var key = error.Code == nameof(IdentityErrorDescriber.PasswordMismatch)
                    ? nameof(model.CurrentPassword)
                    : nameof(model.NewPassword);
                ModelState.AddModelError(key, error.Description);
            }
            return View(model);
        }

        await signInManager.RefreshSignInAsync(user);
        logger.LogInformation("Потребител {UserId} смени паролата си.", user.Id);
        TempData.Success("Паролата е сменена успешно.");
        return RedirectToAction(nameof(Profile));
    }

    private async Task<ProfileViewModel> BuildProfileAsync(ApplicationUser user, ProfileViewModel? posted)
    {
        var roles = await userManager.GetRolesAsync(user);
        return new ProfileViewModel
        {
            FirstName = posted?.FirstName ?? user.FirstName,
            LastName = posted?.LastName ?? user.LastName,
            PhoneNumber = posted is null ? user.PhoneNumber : posted.PhoneNumber,
            Email = user.Email ?? "",
            RegisteredOn = user.RegisteredOn,
            Roles = roles.Select(AppRoles.DisplayName).ToList(),
            ActiveEnrollments = await db.Enrollments.CountAsync(e =>
                e.StudentId == user.Id && (e.Status == EnrollmentStatus.Approved || e.Status == EnrollmentStatus.Pending)),
            ManagedSchools = await db.DanceSchools.CountAsync(s => s.ManagerId == user.Id)
        };
    }

    private IActionResult RedirectToLocal(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Home");
}
