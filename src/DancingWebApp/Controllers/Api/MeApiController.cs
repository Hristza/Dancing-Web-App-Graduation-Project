using DancingWebApp.Infrastructure;
using DancingWebApp.Models.Enrollments;
using DancingWebApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DancingWebApp.Controllers.Api;

/// <summary>
/// Данни на влезлия потребител. Без вход връща 401 вместо пренасочване.
/// </summary>
[ApiController]
[Route("api/me")]
[Authorize]
public class MeApiController(IEnrollmentService enrollments) : ControllerBase
{
    /// <summary>Всички записвания на текущия потребител.</summary>
    [HttpGet("enrollments")]
    [ProducesResponseType<IReadOnlyList<MyEnrollmentItem>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<MyEnrollmentItem>>> GetEnrollments() =>
        Ok(await enrollments.GetForStudentAsync(User.GetUserId()!));

    /// <summary>Седмичният график на текущия потребител (само одобрени курсове).</summary>
    [HttpGet("schedule")]
    [ProducesResponseType<IReadOnlyList<ScheduleEntry>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<ScheduleEntry>>> GetSchedule() =>
        Ok(await enrollments.GetWeeklyScheduleAsync(User.GetUserId()!));
}
