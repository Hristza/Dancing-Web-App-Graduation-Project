using DancingWebApp.Models.Catalog;

namespace DancingWebApp.Models.Home;

// Данни за началната страница.
public class HomeViewModel
{
    public HomeStats Stats { get; init; } = new();
    public IReadOnlyList<StyleItem> Styles { get; init; } = [];
    public IReadOnlyList<string> Cities { get; init; } = [];
    public IReadOnlyList<CourseListItem> FeaturedCourses { get; init; } = [];
}

// Страница за грешка със статус код (404, 403, 429 и др.).
public class HttpStatusViewModel
{
    public int StatusCode { get; init; }
    public string Title { get; init; } = "";
    public string Message { get; init; } = "";
    public string Icon { get; init; } = "bi-emoji-frown";
}
