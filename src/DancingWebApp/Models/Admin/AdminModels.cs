using System.ComponentModel.DataAnnotations;
using DancingWebApp.Data.Enums;
using DancingWebApp.Models.Catalog;

namespace DancingWebApp.Models.Admin;

// Модели на административния панел.

public class AdminDashboardViewModel
{
    public int UserCount { get; init; }
    public int StudentCount { get; init; }
    public int ManagerCount { get; init; }
    public int AdminCount { get; init; }
    public int SchoolCount { get; init; }
    public int CourseCount { get; init; }
    public int ActiveCourseCount { get; init; }
    public int SessionCount { get; init; }
    public IReadOnlyDictionary<EnrollmentStatus, int> EnrollmentsByStatus { get; init; } = new Dictionary<EnrollmentStatus, int>();
    public IReadOnlyList<StyleStat> EnrollmentsByStyle { get; init; } = [];
    public IReadOnlyList<AdminUserItem> NewestUsers { get; init; } = [];

    public int EnrollmentCount => EnrollmentsByStatus.Values.Sum();
    public int Count(EnrollmentStatus status) => EnrollmentsByStatus.TryGetValue(status, out var value) ? value : 0;
}

public record StyleStat(int StyleId, string Name, int CourseCount, int ApprovedCount);

public class AdminUserItem
{
    public string Id { get; init; } = "";
    public string FullName { get; init; } = "";
    public string Email { get; init; } = "";
    public string? Phone { get; init; }
    public DateTime RegisteredOn { get; init; }
    public IReadOnlyList<string> Roles { get; init; } = [];
    public bool IsLocked { get; init; }
    public int ManagedSchoolCount { get; init; }
    public int ActiveEnrollmentCount { get; init; }

    public string PrimaryRole => Roles.Count > 0 ? Roles[0] : "";
}

public class UserIndexViewModel
{
    public string? Search { get; init; }
    public string? Role { get; init; }
    public PagedResult<AdminUserItem> Users { get; init; } = new();
    public string CurrentUserId { get; init; } = "";
}

public class StyleFormModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Въведете име на стила.")]
    [StringLength(50, ErrorMessage = "Името може да е до {1} символа.")]
    [Display(Name = "Име")]
    public string Name { get; set; } = "";

    [StringLength(500, ErrorMessage = "Описанието може да е до {1} символа.")]
    [Display(Name = "Описание")]
    public string? Description { get; set; }
}
