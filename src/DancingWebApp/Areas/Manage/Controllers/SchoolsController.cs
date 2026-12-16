using DancingWebApp.Data;
using DancingWebApp.Data.Entities;
using DancingWebApp.Infrastructure;
using DancingWebApp.Models.Manage;
using DancingWebApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DancingWebApp.Areas.Manage.Controllers;

// Създаване, редакция и изтриване на школи.
// Управителят създава школи на свое име и редактира само своите; администраторът – всички.
public class SchoolsController(
    ISchoolService schools,
    ICatalogService catalog,
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager) : ManageControllerBase(schools)
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(await Schools.GetManagedSchoolsAsync(User));

    [HttpGet]
    public async Task<IActionResult> Create() =>
        View("Form", await FillListsAsync(new SchoolFormModel { ManagerId = IsAdmin ? null : User.GetUserId() }));

    [HttpPost]
    public async Task<IActionResult> Create(SchoolFormModel model)
    {
        var managerId = IsAdmin ? model.ManagerId : User.GetUserId();
        await ValidateManagerAsync(managerId);
        if (!ModelState.IsValid)
        {
            return View("Form", await FillListsAsync(model));
        }

        var school = new DanceSchool { ManagerId = managerId! };
        Apply(model, school);
        db.DanceSchools.Add(school);
        await db.SaveChangesAsync();

        TempData.Success($"Школата „{school.Name}“ е създадена. Добавете инструктори и курсове.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var school = await db.DanceSchools.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (school is null)
        {
            return NotFound();
        }
        if (!await CanManageSchoolAsync(id))
        {
            return Forbid();
        }

        var model = new SchoolFormModel
        {
            Id = school.Id,
            Name = school.Name,
            Description = school.Description,
            City = school.City,
            Address = school.Address,
            Phone = school.Phone,
            Email = school.Email,
            LogoUrl = school.LogoUrl,
            ManagerId = school.ManagerId
        };
        return View("Form", await FillListsAsync(model));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, SchoolFormModel model)
    {
        var school = await db.DanceSchools.FirstOrDefaultAsync(s => s.Id == id);
        if (school is null)
        {
            return NotFound();
        }
        if (!await CanManageSchoolAsync(id))
        {
            return Forbid();
        }

        model.Id = id;
        if (IsAdmin)
        {
            await ValidateManagerAsync(model.ManagerId);
        }
        if (!ModelState.IsValid)
        {
            return View("Form", await FillListsAsync(model));
        }

        Apply(model, school);
        if (IsAdmin)
        {
            school.ManagerId = model.ManagerId!;
        }
        await db.SaveChangesAsync();

        TempData.Success("Промените по школата са запазени.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await Schools.DeleteSchoolAsync(id);
        if (result.Succeeded)
        {
            TempData.Success("Школата и всички нейни курсове са изтрити.");
        }
        else
        {
            TempData.Error(result.Error!);
        }
        return RedirectToAction(nameof(Index));
    }

    private static void Apply(SchoolFormModel model, DanceSchool school)
    {
        school.Name = model.Name.Trim();
        school.Description = model.Description.Trim();
        school.City = model.City.Trim();
        school.Address = model.Address.Trim();
        school.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();
        school.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();
        school.LogoUrl = string.IsNullOrWhiteSpace(model.LogoUrl) ? null : model.LogoUrl.Trim();
    }

    // Управителят на школа трябва да е съществуващ потребител с роля „Управител на школа“.
    private async Task ValidateManagerAsync(string? managerId)
    {
        var manager = string.IsNullOrEmpty(managerId) ? null : await userManager.FindByIdAsync(managerId);
        if (manager is null || !await userManager.IsInRoleAsync(manager, AppRoles.SchoolManager))
        {
            ModelState.AddModelError(nameof(SchoolFormModel.ManagerId), "Изберете управител с роля „Управител на школа“.");
        }
    }

    private async Task<SchoolFormModel> FillListsAsync(SchoolFormModel model)
    {
        model.Cities = await catalog.GetCitiesAsync();
        if (IsAdmin)
        {
            var managers = await userManager.GetUsersInRoleAsync(AppRoles.SchoolManager);
            model.Managers = managers
                .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
                .Select(u => new SelectListItem($"{u.FullName} ({u.Email})", u.Id, u.Id == model.ManagerId))
                .ToList();
        }
        return model;
    }
}
