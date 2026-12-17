using DancingWebApp.Data.Enums;

namespace DancingWebApp.Models.Catalog;

// Модели на страниците от публичния каталог.

public class CourseIndexViewModel
{
    public CourseFilter Filter { get; init; } = new();
    public PagedResult<CourseListItem> Result { get; init; } = new();
    public IReadOnlyList<StyleItem> Styles { get; init; } = [];
    public IReadOnlyList<string> Cities { get; init; } = [];
    public IReadOnlyList<SchoolListItem> Schools { get; init; } = [];
}

public class CourseDetailsViewModel
{
    public CourseDetails Course { get; init; } = new();
    public EnrollmentStatus? MyStatus { get; init; }
    public bool IsSignedIn { get; init; }
    public bool IsStudent { get; init; }
    public bool CanManage { get; init; }
    public IReadOnlyList<CourseListItem> Related { get; init; } = [];
}

public class SchoolIndexViewModel
{
    public string? Search { get; init; }
    public string? City { get; init; }
    public IReadOnlyList<SchoolListItem> Schools { get; init; } = [];
    public IReadOnlyList<string> Cities { get; init; } = [];
}

public class SchoolDetailsViewModel
{
    public SchoolDetails School { get; init; } = new();
    public bool CanManage { get; init; }
}
