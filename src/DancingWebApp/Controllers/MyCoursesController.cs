using DancingWebApp.Data;
using DancingWebApp.Infrastructure;
using DancingWebApp.Models.Enrollments;
using DancingWebApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DancingWebApp.Controllers;

// „Моите курсове“: записванията и седмичният график на курсиста.
[Authorize(Roles = AppRoles.Student)]
public class MyCoursesController(IEnrollmentService enrollments, TimeProvider clock) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.GetUserId()!;
        var today = Display.ToLocal(clock.GetUtcNow().UtcDateTime).DayOfWeek;

        return View(new MyCoursesViewModel
        {
            Enrollments = await enrollments.GetForStudentAsync(userId),
            Schedule = await enrollments.GetWeeklyScheduleAsync(userId),
            Today = today
        });
    }
}
