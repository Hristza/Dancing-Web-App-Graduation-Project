using DancingWebApp.Data;
using DancingWebApp.Data.Entities;
using DancingWebApp.Infrastructure;
using DancingWebApp.Models.Admin;
using DancingWebApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DancingWebApp.Areas.Admin.Controllers;

// Номенклатура на танцовите стилове (използва се от всички школи).
[Area("Admin")]
[Authorize(Roles = AppRoles.Administrator)]
public class StylesController(ApplicationDbContext db, ICatalogService catalog, ISchoolService schools) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var counts = await db.DanceStyles
            .Select(s => new { s.Id, Total = s.Courses.Count })
            .ToDictionaryAsync(s => s.Id, s => s.Total);
        ViewData["TotalCourses"] = counts;
        return View(await catalog.GetStylesAsync());
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new StyleFormModel());

    [HttpPost]
    public async Task<IActionResult> Create(StyleFormModel model)
    {
        await ValidateUniqueAsync(model);
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var style = new DanceStyle
        {
            Name = model.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim()
        };
        db.DanceStyles.Add(style);
        await db.SaveChangesAsync();

        TempData.Success($"Стилът „{style.Name}“ е добавен.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var style = await db.DanceStyles.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (style is null)
        {
            return NotFound();
        }
        return View("Form", new StyleFormModel { Id = style.Id, Name = style.Name, Description = style.Description });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, StyleFormModel model)
    {
        var style = await db.DanceStyles.FirstOrDefaultAsync(s => s.Id == id);
        if (style is null)
        {
            return NotFound();
        }

        model.Id = id;
        await ValidateUniqueAsync(model);
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        style.Name = model.Name.Trim();
        style.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        await db.SaveChangesAsync();

        TempData.Success("Промените по стила са запазени.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await schools.DeleteStyleAsync(id);
        if (result.Succeeded)
        {
            TempData.Success("Стилът е изтрит.");
        }
        else
        {
            TempData.Error(result.Error!);
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateUniqueAsync(StyleFormModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
        {
            return;
        }
        // Стиловете са малко, затова сравнението е в паметта: така не зависи от
        // правилата за главни/малки букви на конкретната база данни (кирилица).
        var name = model.Name.Trim();
        var others = await db.DanceStyles.Where(s => s.Id != model.Id).Select(s => s.Name).ToListAsync();
        if (others.Any(other => string.Equals(other.Trim(), name, StringComparison.CurrentCultureIgnoreCase)))
        {
            ModelState.AddModelError(nameof(model.Name), "Вече има стил с това име.");
        }
    }
}
