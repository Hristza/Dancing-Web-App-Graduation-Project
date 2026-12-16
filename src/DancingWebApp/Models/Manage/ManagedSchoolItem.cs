namespace DancingWebApp.Models.Manage;

// Школа в раздела „Управление“ с броячи за бърз преглед.
public class ManagedSchoolItem
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string City { get; init; } = "";
    public string? LogoUrl { get; init; }
    public string ManagerName { get; init; } = "";
    public string ManagerEmail { get; init; } = "";
    public int CourseCount { get; init; }
    public int ActiveCourseCount { get; init; }
    public int InstructorCount { get; init; }
    public int PendingCount { get; init; }
    public int ApprovedCount { get; init; }
}
