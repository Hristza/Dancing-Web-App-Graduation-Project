using DancingWebApp.Data;
using DancingWebApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DancingWebApp.Areas.Manage.Controllers;

// Общо за контролерите от раздела „Управление“: достъп само за управители и администратори
// и помощни методи за проверка дали потребителят управлява дадена школа.
[Area("Manage")]
[Authorize(Roles = AppRoles.AdministratorOrManager)]
public abstract class ManageControllerBase(ISchoolService schools) : Controller
{
    protected ISchoolService Schools { get; } = schools;

    protected bool IsAdmin => User.IsInRole(AppRoles.Administrator);

    // Падащо меню със школите, които потребителят управлява.
    protected async Task<IReadOnlyList<SelectListItem>> SchoolOptionsAsync(int? selected = null)
    {
        var managed = await Schools.GetManagedSchoolsAsync(User);
        return managed
            .Select(s => new SelectListItem($"{s.Name} ({s.City})", s.Id.ToString(), s.Id == selected))
            .ToList();
    }

    protected Task<bool> CanManageSchoolAsync(int schoolId) => Schools.CanManageSchoolAsync(User, schoolId);

    protected IActionResult RedirectToLocalOr(string? returnUrl, string action, object? routeValues = null) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(action, routeValues);
}
