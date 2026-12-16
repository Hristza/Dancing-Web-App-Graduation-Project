using DancingWebApp.Models.Catalog;
using DancingWebApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace DancingWebApp.Controllers;

// Публичен списък и профил на школите.
public class SchoolsController(ICatalogService catalog, ISchoolService schools) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? city)
    {
        return View(new SchoolIndexViewModel
        {
            Search = search,
            City = city,
            Schools = await catalog.SearchSchoolsAsync(search, city),
            Cities = await catalog.GetCitiesAsync()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var school = await catalog.GetSchoolAsync(id);
        if (school is null)
        {
            return NotFound();
        }
        return View(new SchoolDetailsViewModel
        {
            School = school,
            CanManage = User.Identity?.IsAuthenticated == true && await schools.CanManageSchoolAsync(User, id)
        });
    }
}
