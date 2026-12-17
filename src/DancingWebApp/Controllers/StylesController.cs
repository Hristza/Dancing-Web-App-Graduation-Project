using DancingWebApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace DancingWebApp.Controllers;

// Списък на танцовите стилове с брой активни курсове.
public class StylesController(ICatalogService catalog) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(await catalog.GetStylesAsync());
}
