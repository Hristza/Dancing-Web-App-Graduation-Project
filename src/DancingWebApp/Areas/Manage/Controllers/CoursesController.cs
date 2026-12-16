using DancingWebApp.Data;
using DancingWebApp.Data.Entities;
using DancingWebApp.Data.Enums;
using DancingWebApp.Infrastructure;
using DancingWebApp.Models.Manage;
using DancingWebApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DancingWebApp.Areas.Manage.Controllers;

// Курсове на школите: създаване, редакция, изтриване, седмичен график и списък с курсисти.
public class CoursesController(
    ISchoolService schools,
    IScheduleService schedule,
    IEnrollmentService enrollments,
    ApplicationDbContext db) : ManageControllerBase(schools)
{
    [HttpGet]
    public async Task<IActionResult> Index(int? schoolId)
    {
        var ids = await Schools.GetManagedSchoolIdsAsync(User);
        var query = db.Courses.AsNoTracking();
        if (ids is not null)
        {
            query = query.Where(c => ids.Contains(c.DanceSchoolId));
        }
        if (schoolId.HasValue)
        {
            query = query.Where(c => c.DanceSchoolId == schoolId.Value);
        }

        return View(new CourseManageIndexViewModel
        {
            SchoolId = schoolId,
            Schools = await SchoolOptionsAsync(schoolId),
            Courses = await Project(query.OrderBy(c => c.DanceSchool.Name).ThenBy(c => c.Title)).ToListAsync()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? schoolId)
    {
        var model = await FillListsAsync(new CourseFormModel { SchoolId = schoolId });
        if (model.Schools.Count == 0)
        {
            TempData.Error("Първо създайте школа, за да добавите курсове.");
            return RedirectToAction("Index", "Schools");
        }
        if (model.Schools.Count == 1)
        {
            model.SchoolId = int.Parse(model.Schools[0].Value);
        }
        return View("Form", model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CourseFormModel model)
    {
        if (model.SchoolId.HasValue && !await CanManageSchoolAsync(model.SchoolId.Value))
        {
            return Forbid();
        }
        await ValidateAsync(model, courseId: null);
        if (!ModelState.IsValid)
        {
            return View("Form", await FillListsAsync(model));
        }

        var course = new Course { DanceSchoolId = model.SchoolId!.Value };
        Apply(model, course);
        db.Courses.Add(course);
        await db.SaveChangesAsync();

        TempData.Success($"Курсът „{course.Title}“ е създаден. Добавете седмичния му график.");
        return RedirectToAction(nameof(Schedule), new { id = course.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var course = await db.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (course is null)
        {
            return NotFound();
        }
        if (!await CanManageSchoolAsync(course.DanceSchoolId))
        {
            return Forbid();
        }

        var model = new CourseFormModel
        {
            Id = course.Id,
            SchoolId = course.DanceSchoolId,
            Title = course.Title,
            Description = course.Description,
            DanceStyleId = course.DanceStyleId,
            InstructorId = course.InstructorId,
            Level = course.Level,
            MonthlyPrice = course.MonthlyPrice,
            Capacity = course.Capacity,
            IsActive = course.IsActive
        };
        return View("Form", await FillListsAsync(model));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, CourseFormModel model)
    {
        var course = await db.Courses.FirstOrDefaultAsync(c => c.Id == id);
        if (course is null)
        {
            return NotFound();
        }
        if (!await CanManageSchoolAsync(course.DanceSchoolId))
        {
            return Forbid();
        }

        // Курсът остава в своята школа.
        model.Id = id;
        model.SchoolId = course.DanceSchoolId;
        ModelState.Remove(nameof(model.SchoolId));
        await ValidateAsync(model, id);

        // Новият инструктор (или повторно активираният курс) не трябва да има застъпване в графика.
        // Неактивните курсове не са в графика, затова за тях проверка не се прави.
        var instructorChanged = model.InstructorId.HasValue && model.InstructorId != course.InstructorId;
        var reactivated = !course.IsActive;
        if (ModelState.IsValid && model.IsActive && (instructorChanged || reactivated))
        {
            var availability = await schedule.CheckInstructorAvailabilityAsync(model.InstructorId!.Value, id);
            if (!availability.Succeeded)
            {
                ModelState.AddModelError(nameof(model.InstructorId), availability.Error!);
            }
        }
        if (!ModelState.IsValid)
        {
            return View("Form", await FillListsAsync(model));
        }

        Apply(model, course);
        await db.SaveChangesAsync();

        TempData.Success("Промените по курса са запазени.");
        return RedirectToAction(nameof(Index), new { schoolId = course.DanceSchoolId });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var schoolId = await Schools.GetSchoolIdOfCourseAsync(id);
        if (schoolId is null)
        {
            return NotFound();
        }
        if (!await CanManageSchoolAsync(schoolId.Value))
        {
            return Forbid();
        }

        var result = await Schools.DeleteCourseAsync(id);
        if (result.Succeeded)
        {
            TempData.Success("Курсът е изтрит заедно с графика и записванията.");
        }
        else
        {
            TempData.Error(result.Error!);
        }
        return RedirectToAction(nameof(Index), new { schoolId });
    }

    [HttpGet]
    public async Task<IActionResult> Schedule(int id)
    {
        var course = await Project(db.Courses.AsNoTracking().Where(c => c.Id == id)).FirstOrDefaultAsync();
        if (course is null)
        {
            return NotFound();
        }
        if (!await CanManageSchoolAsync(course.SchoolId))
        {
            return Forbid();
        }
        return View(await BuildScheduleAsync(course, new SessionFormModel()));
    }

    [HttpPost]
    public async Task<IActionResult> AddSession(int id, [Bind(Prefix = "NewSession")] SessionFormModel model)
    {
        var course = await Project(db.Courses.AsNoTracking().Where(c => c.Id == id)).FirstOrDefaultAsync();
        if (course is null)
        {
            return NotFound();
        }
        if (!await CanManageSchoolAsync(course.SchoolId))
        {
            return Forbid();
        }

        if (ModelState.IsValid)
        {
            var result = await schedule.AddSessionAsync(id, model.DayOfWeek!.Value, model.StartTime!.Value, model.EndTime!.Value);
            if (result.Succeeded)
            {
                TempData.Success($"Добавено занятие: {Display.DayName(model.DayOfWeek.Value)}, {Display.TimeRange(model.StartTime.Value, model.EndTime.Value)}.");
                return RedirectToAction(nameof(Schedule), new { id });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }
        return View(nameof(Schedule), await BuildScheduleAsync(course, model));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteSession(int id, int sessionId)
    {
        var schoolId = await Schools.GetSchoolIdOfSessionAsync(sessionId);
        if (schoolId is null)
        {
            return NotFound();
        }
        if (!await CanManageSchoolAsync(schoolId.Value))
        {
            return Forbid();
        }

        var result = await schedule.DeleteSessionAsync(sessionId);
        if (result.Succeeded)
        {
            TempData.Success("Занятието е премахнато от графика.");
        }
        else
        {
            TempData.Error(result.Error!);
        }
        return RedirectToAction(nameof(Schedule), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Students(int id)
    {
        var course = await Project(db.Courses.AsNoTracking().Where(c => c.Id == id)).FirstOrDefaultAsync();
        if (course is null)
        {
            return NotFound();
        }
        if (!await CanManageSchoolAsync(course.SchoolId))
        {
            return Forbid();
        }

        return View(new CourseStudentsViewModel
        {
            Course = course,
            Requests = await enrollments.GetRequestsAsync([course.SchoolId], courseId: id)
        });
    }

    private async Task<CourseScheduleViewModel> BuildScheduleAsync(ManageCourseItem course, SessionFormModel form)
    {
        var sessions = await db.CourseSessions.AsNoTracking()
            .Where(s => s.CourseId == course.Id)
            .Select(s => new SessionRow { Id = s.Id, DayOfWeek = s.DayOfWeek, StartTime = s.StartTime, EndTime = s.EndTime })
            .ToListAsync();

        return new CourseScheduleViewModel
        {
            Course = course,
            Sessions = sessions.OrderBy(s => Display.DayOrder(s.DayOfWeek)).ThenBy(s => s.StartTime).ToList(),
            NewSession = form
        };
    }

    private async Task ValidateAsync(CourseFormModel model, int? courseId)
    {
        if (!ModelState.IsValid || model.SchoolId is null || model.InstructorId is null || model.DanceStyleId is null || model.Capacity is null)
        {
            return;
        }
        var result = await Schools.ValidateCourseAsync(
            model.SchoolId.Value, model.InstructorId.Value, model.DanceStyleId.Value, model.Capacity.Value, courseId);
        if (!result.Succeeded)
        {
            var key = result.Error!.Contains("инструктор", StringComparison.OrdinalIgnoreCase) ? nameof(model.InstructorId)
                : result.Error.Contains("стил", StringComparison.OrdinalIgnoreCase) ? nameof(model.DanceStyleId)
                : nameof(model.Capacity);
            ModelState.AddModelError(key, result.Error);
        }
    }

    private static void Apply(CourseFormModel model, Course course)
    {
        course.Title = model.Title.Trim();
        course.Description = model.Description.Trim();
        course.DanceStyleId = model.DanceStyleId!.Value;
        course.InstructorId = model.InstructorId!.Value;
        course.Level = model.Level;
        course.MonthlyPrice = Math.Round(model.MonthlyPrice!.Value, 2);
        course.Capacity = model.Capacity!.Value;
        course.IsActive = model.IsActive;
    }

    private async Task<CourseFormModel> FillListsAsync(CourseFormModel model)
    {
        var ids = await Schools.GetManagedSchoolIdsAsync(User);
        model.Schools = await SchoolOptionsAsync(model.SchoolId);
        model.Styles = await db.DanceStyles.AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem(s.Name, s.Id.ToString()))
            .ToListAsync();

        var instructors = db.Instructors.AsNoTracking();
        if (ids is not null)
        {
            instructors = instructors.Where(i => ids.Contains(i.DanceSchoolId));
        }
        model.Instructors = await instructors
            .OrderBy(i => i.DanceSchool.Name).ThenBy(i => i.FirstName).ThenBy(i => i.LastName)
            .Select(i => new InstructorOption(i.Id, i.FirstName + " " + i.LastName, i.DanceSchoolId, i.DanceSchool.Name))
            .ToListAsync();
        return model;
    }

    private static IQueryable<ManageCourseItem> Project(IQueryable<Course> query) =>
        query.Select(c => new ManageCourseItem
        {
            Id = c.Id,
            Title = c.Title,
            SchoolId = c.DanceSchoolId,
            SchoolName = c.DanceSchool.Name,
            StyleId = c.DanceStyleId,
            StyleName = c.DanceStyle.Name,
            InstructorName = c.Instructor.FirstName + " " + c.Instructor.LastName,
            Level = c.Level,
            MonthlyPrice = c.MonthlyPrice,
            Capacity = c.Capacity,
            ApprovedCount = c.Enrollments.Count(e => e.Status == EnrollmentStatus.Approved),
            PendingCount = c.Enrollments.Count(e => e.Status == EnrollmentStatus.Pending),
            SessionCount = c.Sessions.Count,
            IsActive = c.IsActive
        });
}
