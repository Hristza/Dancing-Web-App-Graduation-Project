using DancingWebApp.Data.Enums;
using DancingWebApp.Infrastructure;
using DancingWebApp.Models.Manage;
using DancingWebApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace DancingWebApp.Areas.Manage.Controllers;

// Заявки за записване в курсовете на школите: преглед, одобряване и отказ.
public class EnrollmentsController(ISchoolService schools, IEnrollmentService enrollments) : ManageControllerBase(schools)
{
    [HttpGet]
    public async Task<IActionResult> Index(EnrollmentStatus? status = EnrollmentStatus.Pending, int? schoolId = null, bool all = false)
    {
        var managed = await Schools.GetManagedSchoolIdsAsync(User);
        IReadOnlyCollection<int>? scope = managed;
        if (schoolId.HasValue)
        {
            if (!await CanManageSchoolAsync(schoolId.Value))
            {
                return Forbid();
            }
            scope = [schoolId.Value];
        }

        var everything = await enrollments.GetRequestsAsync(scope);
        var selected = all ? null : status;

        return View(new EnrollmentIndexViewModel
        {
            Status = selected,
            SchoolId = schoolId,
            Schools = await SchoolOptionsAsync(schoolId),
            Requests = selected.HasValue ? everything.Where(r => r.Status == selected.Value).ToList() : everything,
            Counts = everything.GroupBy(r => r.Status).ToDictionary(g => g.Key, g => g.Count())
        });
    }

    [HttpPost]
    public async Task<IActionResult> Approve(int courseId, string studentId, string? returnUrl)
    {
        if (!await CanManageCourseAsync(courseId))
        {
            return Forbid();
        }
        var result = await enrollments.ApproveAsync(courseId, studentId);
        if (result.Succeeded)
        {
            TempData.Success("Заявката е одобрена.");
        }
        else
        {
            TempData.Error(result.Error!);
        }
        return RedirectToLocalOr(returnUrl, nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Reject(int courseId, string studentId, string? returnUrl)
    {
        if (!await CanManageCourseAsync(courseId))
        {
            return Forbid();
        }
        var result = await enrollments.RejectAsync(courseId, studentId);
        if (result.Succeeded)
        {
            TempData.Success("Заявката е отказана.");
        }
        else
        {
            TempData.Error(result.Error!);
        }
        return RedirectToLocalOr(returnUrl, nameof(Index));
    }

    private async Task<bool> CanManageCourseAsync(int courseId)
    {
        var schoolId = await Schools.GetSchoolIdOfCourseAsync(courseId);
        return schoolId.HasValue && await CanManageSchoolAsync(schoolId.Value);
    }
}
