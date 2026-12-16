using DancingWebApp.Data.Enums;
using DancingWebApp.Infrastructure;

namespace DancingWebApp.Models.Catalog;

// Модели за публичния каталог (школи, курсове, стилове). Използват се от изгледите и от REST интерфейса.

public enum CourseSort
{
    Title = 0,
    PriceAscending = 1,
    PriceDescending = 2,
    Newest = 3
}

// Критерии за търсене на курсове. Всички полета са по желание.
public class CourseFilter
{
    public string? Search { get; set; }
    public string? City { get; set; }
    public int? StyleId { get; set; }
    public SkillLevel? Level { get; set; }
    public decimal? MaxPrice { get; set; }
    public int? SchoolId { get; set; }
    public DayOfWeek? Day { get; set; }
    public bool OnlyAvailable { get; set; }
    public CourseSort Sort { get; set; } = CourseSort.Title;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 9;

    public bool HasCriteria =>
        !string.IsNullOrWhiteSpace(Search) || !string.IsNullOrWhiteSpace(City) || StyleId.HasValue ||
        Level.HasValue || MaxPrice.HasValue || SchoolId.HasValue || Day.HasValue || OnlyAvailable;
}

public record SessionItem(DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime)
{
    public string DayName => Display.DayName(DayOfWeek);
    public string DayShort => Display.DayShort(DayOfWeek);
    public string Time => Display.TimeRange(StartTime, EndTime);
}

public class CourseListItem
{
    public int Id { get; init; }
    public string Title { get; init; } = "";
    public SkillLevel Level { get; init; }
    public decimal MonthlyPrice { get; init; }
    public int Capacity { get; init; }
    public int ApprovedCount { get; init; }
    public int SchoolId { get; init; }
    public string SchoolName { get; init; } = "";
    public string City { get; init; } = "";
    public int StyleId { get; init; }
    public string StyleName { get; init; } = "";
    public string InstructorName { get; init; } = "";
    public IReadOnlyList<SessionItem> Sessions { get; set; } = [];

    public int FreeSpots => Math.Max(0, Capacity - ApprovedCount);
    public bool IsFull => FreeSpots == 0;
    public int OccupancyPercent => Capacity == 0 ? 100 : Math.Min(100, ApprovedCount * 100 / Capacity);
}

public class CourseDetails : CourseListItem
{
    public string Description { get; init; } = "";
    public bool IsActive { get; init; }
    public string SchoolAddress { get; init; } = "";
    public string? SchoolPhone { get; init; }
    public string? SchoolEmail { get; init; }
    public string? SchoolLogoUrl { get; init; }
    public int InstructorId { get; init; }
    public string? InstructorBio { get; init; }
    public string? InstructorPhotoUrl { get; init; }
    public string? StyleDescription { get; init; }
    public int PendingCount { get; init; }
}

public class SchoolListItem
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string City { get; init; } = "";
    public string Address { get; init; } = "";
    public string Description { get; init; } = "";
    public string? LogoUrl { get; init; }
    public int CourseCount { get; init; }
    public int InstructorCount { get; init; }
    public IReadOnlyList<string> Styles { get; set; } = [];
}

public class InstructorItem
{
    public int Id { get; init; }
    public string FullName { get; init; } = "";
    public string? Bio { get; init; }
    public string? PhotoUrl { get; init; }
    public int CourseCount { get; init; }
}

public class SchoolDetails : SchoolListItem
{
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public DateTime CreatedOn { get; init; }
    public string ManagerName { get; init; } = "";
    public IReadOnlyList<InstructorItem> Instructors { get; init; } = [];
    public IReadOnlyList<CourseListItem> Courses { get; set; } = [];
}

public class StyleItem
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string? Description { get; init; }
    public int CourseCount { get; init; }
}

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int TotalCount { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }

    public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}

public class HomeStats
{
    public int SchoolCount { get; init; }
    public int CourseCount { get; init; }
    public int InstructorCount { get; init; }
    public int CityCount { get; init; }
}
