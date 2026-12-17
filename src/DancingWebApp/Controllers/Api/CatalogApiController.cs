using DancingWebApp.Models.Catalog;
using DancingWebApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace DancingWebApp.Controllers.Api;

/// <summary>
/// Публичен REST интерфейс на каталога: стилове, градове, школи и курсове (само четене).
/// Може да се използва от мобилно приложение или от сайт на партньор.
/// </summary>
[ApiController]
[Route("api")]
public class CatalogApiController(ICatalogService catalog) : ControllerBase
{
    /// <summary>Всички танцови стилове с броя активни курсове.</summary>
    [HttpGet("styles")]
    [ProducesResponseType<IReadOnlyList<StyleItem>>(StatusCodes.Status200OK, "application/json")]
    public async Task<ActionResult<IReadOnlyList<StyleItem>>> GetStyles() => Ok(await catalog.GetStylesAsync());

    /// <summary>Градовете, в които има школи.</summary>
    [HttpGet("cities")]
    [ProducesResponseType<IReadOnlyList<string>>(StatusCodes.Status200OK, "application/json")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetCities() => Ok(await catalog.GetCitiesAsync());

    /// <summary>Списък на школите с търсене по име и филтър по град.</summary>
    [HttpGet("schools")]
    [ProducesResponseType<IReadOnlyList<SchoolListItem>>(StatusCodes.Status200OK, "application/json")]
    public async Task<ActionResult<IReadOnlyList<SchoolListItem>>> GetSchools(string? search, string? city) =>
        Ok(await catalog.SearchSchoolsAsync(search, city));

    /// <summary>Профил на школа с инструкторите и активните ѝ курсове.</summary>
    [HttpGet("schools/{id:int}")]
    [ProducesResponseType<SchoolDetails>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<SchoolDetails>> GetSchool(int id)
    {
        var school = await catalog.GetSchoolAsync(id);
        return school is null ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Школата не е намерена.") : Ok(school);
    }

    /// <summary>Търсене на активни курсове с филтри, подреждане и страниране.</summary>
    [HttpGet("courses")]
    [ProducesResponseType<PagedResult<CourseListItem>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<PagedResult<CourseListItem>>> GetCourses([FromQuery] CourseFilter filter) =>
        Ok(await catalog.SearchCoursesAsync(filter));

    /// <summary>Подробности за активен курс, включително седмичния график.</summary>
    [HttpGet("courses/{id:int}")]
    [ProducesResponseType<CourseDetails>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<CourseDetails>> GetCourse(int id)
    {
        var course = await catalog.GetCourseAsync(id);
        return course is null ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Курсът не е намерен.") : Ok(course);
    }
}
