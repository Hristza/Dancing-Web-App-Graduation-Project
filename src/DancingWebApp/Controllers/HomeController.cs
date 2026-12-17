using System.Diagnostics;
using DancingWebApp.Models;
using DancingWebApp.Models.Catalog;
using DancingWebApp.Models.Home;
using DancingWebApp.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace DancingWebApp.Controllers;

// Начална страница, поверителност и страници за грешки.
public class HomeController(ICatalogService catalog) : Controller
{
    public async Task<IActionResult> Index()
    {
        var featured = await catalog.SearchCoursesAsync(new CourseFilter
        {
            OnlyAvailable = true,
            Sort = CourseSort.Newest,
            PageSize = 6
        });

        return View(new HomeViewModel
        {
            Stats = await catalog.GetStatsAsync(),
            Styles = await catalog.GetStylesAsync(),
            Cities = await catalog.GetCitiesAsync(),
            FeaturedCourses = featured.Items
        });
    }

    public IActionResult Privacy() => View();

    // Непредвидена грешка на сървъра (извиква се от UseExceptionHandler).
    // Може да дойде и от POST заявка, затова не се проверява антифалшификационен токен.
    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

    // Страница за грешки 404, 403, 429 и др. (извиква се от UseStatusCodePagesWithReExecute).
    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult HttpStatus(int code)
    {
        if (code is < 400 or > 599)
        {
            code = StatusCodes.Status404NotFound;
        }

        var reExecute = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
        Response.StatusCode = reExecute?.OriginalStatusCode ?? code;

        var model = code switch
        {
            StatusCodes.Status400BadRequest => new HttpStatusViewModel
            {
                StatusCode = code,
                Title = "Невалидна заявка",
                Message = "Заявката не можа да бъде обработена. Ако сте изпратили форма, презаредете страницата и опитайте отново.",
                Icon = "bi-exclamation-octagon"
            },
            StatusCodes.Status403Forbidden => new HttpStatusViewModel
            {
                StatusCode = code,
                Title = "Нямате достъп",
                Message = "Тази страница не е достъпна за вашия профил.",
                Icon = "bi-shield-lock"
            },
            StatusCodes.Status429TooManyRequests => new HttpStatusViewModel
            {
                StatusCode = code,
                Title = "Твърде много опити",
                Message = "Направени са твърде много опити за кратко време. Изчакайте минута и опитайте отново.",
                Icon = "bi-hourglass-split"
            },
            >= 500 => new HttpStatusViewModel
            {
                StatusCode = code,
                Title = "Грешка на сървъра",
                Message = "Нещо се обърка от наша страна. Опитайте отново след малко.",
                Icon = "bi-bug"
            },
            _ => new HttpStatusViewModel
            {
                StatusCode = code,
                Title = "Страницата не е намерена",
                Message = "Страницата, която търсите, не съществува или е била премахната.",
                Icon = "bi-signpost-split"
            }
        };
        return View(model);
    }
}
