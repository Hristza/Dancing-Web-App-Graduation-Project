using DancingWebApp.Data;
using DancingWebApp.Data.Entities;
using DancingWebApp.Infrastructure;
using DancingWebApp.Models.Manage;
using DancingWebApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DancingWebApp.Areas.Manage.Controllers;

// Инструкторите на школите, които потребителят управлява.
public class InstructorsController(ISchoolService schools, ApplicationDbContext db) : ManageControllerBase(schools)
{
    [HttpGet]
    public async Task<IActionResult> Index(int? schoolId)
    {
        var ids = await Schools.GetManagedSchoolIdsAsync(User);
        var query = db.Instructors.AsNoTracking();
        if (ids is not null)
        {
            query = query.Where(i => ids.Contains(i.DanceSchoolId));
        }
        if (schoolId.HasValue)
        {
            query = query.Where(i => i.DanceSchoolId == schoolId.Value);
        }

        var instructors = await query
            .OrderBy(i => i.DanceSchool.Name).ThenBy(i => i.FirstName).ThenBy(i => i.LastName)
            .Select(i => new ManageInstructorItem
            {
                Id = i.Id,
                FullName = i.FirstName + " " + i.LastName,
                PhotoUrl = i.PhotoUrl,
                Bio = i.Bio,
                SchoolId = i.DanceSchoolId,
                SchoolName = i.DanceSchool.Name,
                CourseCount = i.Courses.Count
            })
            .ToListAsync();

        return View(new InstructorIndexViewModel
        {
            SchoolId = schoolId,
            Schools = await SchoolOptionsAsync(schoolId),
            Instructors = instructors
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? schoolId)
    {
        var model = new InstructorFormModel { SchoolId = schoolId };
        model.Schools = await SchoolOptionsAsync(schoolId);
        if (model.Schools.Count == 0)
        {
            TempData.Error("Първо създайте школа, за да добавите инструктори.");
            return RedirectToAction("Index", "Schools");
        }
        if (model.Schools.Count == 1)
        {
            model.SchoolId = int.Parse(model.Schools[0].Value);
        }
        return View("Form", model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(InstructorFormModel model)
    {
        if (model.SchoolId.HasValue && !await CanManageSchoolAsync(model.SchoolId.Value))
        {
            return Forbid();
        }
        if (!ModelState.IsValid)
        {
            model.Schools = await SchoolOptionsAsync(model.SchoolId);
            return View("Form", model);
        }

        var instructor = new Instructor { DanceSchoolId = model.SchoolId!.Value };
        Apply(model, instructor);
        db.Instructors.Add(instructor);
        await db.SaveChangesAsync();

        TempData.Success($"Инструкторът {instructor.FirstName} {instructor.LastName} е добавен.");
        return RedirectToAction(nameof(Index), new { schoolId = instructor.DanceSchoolId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var instructor = await db.Instructors.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
        if (instructor is null)
        {
            return NotFound();
        }
        if (!await CanManageSchoolAsync(instructor.DanceSchoolId))
        {
            return Forbid();
        }

        return View("Form", new InstructorFormModel
        {
            Id = instructor.Id,
            SchoolId = instructor.DanceSchoolId,
            FirstName = instructor.FirstName,
            LastName = instructor.LastName,
            Bio = instructor.Bio,
            PhotoUrl = instructor.PhotoUrl,
            Schools = await SchoolOptionsAsync(instructor.DanceSchoolId)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, InstructorFormModel model)
    {
        var instructor = await db.Instructors.FirstOrDefaultAsync(i => i.Id == id);
        if (instructor is null)
        {
            return NotFound();
        }
        if (!await CanManageSchoolAsync(instructor.DanceSchoolId))
        {
            return Forbid();
        }

        // Инструкторът остава в своята школа (курсовете му са там).
        model.Id = id;
        model.SchoolId = instructor.DanceSchoolId;
        ModelState.Remove(nameof(model.SchoolId));
        if (!ModelState.IsValid)
        {
            model.Schools = await SchoolOptionsAsync(instructor.DanceSchoolId);
            return View("Form", model);
        }

        Apply(model, instructor);
        await db.SaveChangesAsync();

        TempData.Success("Данните на инструктора са запазени.");
        return RedirectToAction(nameof(Index), new { schoolId = instructor.DanceSchoolId });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var schoolId = await Schools.GetSchoolIdOfInstructorAsync(id);
        if (schoolId is null)
        {
            return NotFound();
        }
        if (!await CanManageSchoolAsync(schoolId.Value))
        {
            return Forbid();
        }

        var result = await Schools.DeleteInstructorAsync(id);
        if (result.Succeeded)
        {
            TempData.Success("Инструкторът е изтрит.");
        }
        else
        {
            TempData.Error(result.Error!);
        }
        return RedirectToAction(nameof(Index), new { schoolId });
    }

    private static void Apply(InstructorFormModel model, Instructor instructor)
    {
        instructor.FirstName = model.FirstName.Trim();
        instructor.LastName = model.LastName.Trim();
        instructor.Bio = string.IsNullOrWhiteSpace(model.Bio) ? null : model.Bio.Trim();
        instructor.PhotoUrl = string.IsNullOrWhiteSpace(model.PhotoUrl) ? null : model.PhotoUrl.Trim();
    }
}
