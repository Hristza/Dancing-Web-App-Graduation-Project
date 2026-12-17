using DancingWebApp.Data;
using DancingWebApp.Infrastructure;
using DancingWebApp.Models.Catalog;
using DancingWebApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DancingWebApp.Controllers;

// Каталог на курсовете: търсене, филтриране, детайли и записване.
public class CoursesController(
    ICatalogService catalog,
    IEnrollmentService enrollments,
    ISchoolService schools) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] CourseFilter filter)
    {
        filter.PageSize = 9;
        var result = await catalog.SearchCoursesAsync(filter);
        filter.Page = result.Page;

        return View(new CourseIndexViewModel
        {
            Filter = filter,
            Result = result,
            Styles = await catalog.GetStylesAsync(),
            Cities = await catalog.GetCitiesAsync(),
            Schools = await catalog.SearchSchoolsAsync(null, null)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var course = await catalog.GetCourseAsync(id);
        var canManage = false;

        if (User.IsInRole(AppRoles.Administrator) || User.IsInRole(AppRoles.SchoolManager))
        {
            // Управителят вижда и неактивните курсове на своята школа.
            course ??= await catalog.GetCourseAsync(id, includeInactive: true);
            canManage = course is not null && await schools.CanManageSchoolAsync(User, course.SchoolId);
            if (course is { IsActive: false } && !canManage)
            {
                course = null;
            }
        }
        if (course is null)
        {
            return NotFound();
        }

        var userId = User.GetUserId();
        var isStudent = User.IsInRole(AppRoles.Student);
        var related = await catalog.SearchCoursesAsync(new CourseFilter { StyleId = course.StyleId, PageSize = 4 });

        return View(new CourseDetailsViewModel
        {
            Course = course,
            IsSignedIn = userId is not null,
            IsStudent = isStudent,
            CanManage = canManage,
            MyStatus = isStudent && userId is not null ? await enrollments.GetStatusAsync(userId, id) : null,
            Related = related.Items.Where(c => c.Id != id).Take(3).ToList()
        });
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Student)]
    public async Task<IActionResult> Enroll(int id, string? message)
    {
        var result = await enrollments.EnrollAsync(User.GetUserId()!, id, message);
        if (result.Succeeded)
        {
            TempData.Success("Заявката е изпратена. Школата ще я разгледа и ще получите отговор в „Моите курсове“.");
        }
        else
        {
            TempData.Error(result.Error!);
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Student)]
    public async Task<IActionResult> Cancel(int id, string? returnUrl)
    {
        var result = await enrollments.CancelAsync(User.GetUserId()!, id);
        if (result.Succeeded)
        {
            TempData.Success("Записването е отменено.");
        }
        else
        {
            TempData.Error(result.Error!);
        }
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Details), new { id });
    }
}
