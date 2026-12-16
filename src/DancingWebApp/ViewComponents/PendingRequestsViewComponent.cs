using DancingWebApp.Data;
using DancingWebApp.Data.Enums;
using DancingWebApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DancingWebApp.ViewComponents;

// Брой чакащи заявки в школите на текущия потребител (показва се в менюто на „Управление“).
public class PendingRequestsViewComponent(ISchoolService schools, ApplicationDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var ids = await schools.GetManagedSchoolIdsAsync(UserClaimsPrincipal);
        var query = db.Enrollments.Where(e => e.Status == EnrollmentStatus.Pending);
        if (ids is not null)
        {
            query = query.Where(e => ids.Contains(e.Course.DanceSchoolId));
        }
        return View(await query.CountAsync());
    }
}
