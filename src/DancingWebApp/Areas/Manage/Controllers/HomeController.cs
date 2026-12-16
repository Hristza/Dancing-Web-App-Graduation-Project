using DancingWebApp.Data.Enums;
using DancingWebApp.Models.Manage;
using DancingWebApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace DancingWebApp.Areas.Manage.Controllers;

// Табло на управителя: школите му, основни показатели и последните чакащи заявки.
public class HomeController(ISchoolService schools, IEnrollmentService enrollments) : ManageControllerBase(schools)
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var managed = await Schools.GetManagedSchoolsAsync(User);
        var ids = await Schools.GetManagedSchoolIdsAsync(User);
        var pending = await enrollments.GetRequestsAsync(ids, EnrollmentStatus.Pending);

        return View(new ManageDashboardViewModel
        {
            Schools = managed,
            LatestPending = pending.Take(5).ToList()
        });
    }
}
