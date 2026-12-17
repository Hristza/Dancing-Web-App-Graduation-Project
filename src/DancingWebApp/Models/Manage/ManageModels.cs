using System.ComponentModel.DataAnnotations;
using DancingWebApp.Data.Enums;
using DancingWebApp.Infrastructure;
using DancingWebApp.Models.Catalog;
using DancingWebApp.Models.Enrollments;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace DancingWebApp.Models.Manage;

// Модели на раздела „Управление“ (за управители на школи и администратори).

public class ManageDashboardViewModel
{
    public IReadOnlyList<ManagedSchoolItem> Schools { get; init; } = [];
    public IReadOnlyList<EnrollmentRequestItem> LatestPending { get; init; } = [];
    public int PendingCount => Schools.Sum(s => s.PendingCount);
    public int ApprovedCount => Schools.Sum(s => s.ApprovedCount);
    public int ActiveCourseCount => Schools.Sum(s => s.ActiveCourseCount);
    public int InstructorCount => Schools.Sum(s => s.InstructorCount);
}

public class SchoolFormModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Въведете име на школата.")]
    [StringLength(100, ErrorMessage = "Името може да е до {1} символа.")]
    [Display(Name = "Име на школата")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Въведете описание.")]
    [StringLength(2000, MinimumLength = 20, ErrorMessage = "Описанието трябва да е между {2} и {1} символа.")]
    [Display(Name = "Описание")]
    public string Description { get; set; } = "";

    [Required(ErrorMessage = "Въведете град.")]
    [StringLength(60, ErrorMessage = "Градът може да е до {1} символа.")]
    [Display(Name = "Град")]
    public string City { get; set; } = "";

    [Required(ErrorMessage = "Въведете адрес.")]
    [StringLength(200, ErrorMessage = "Адресът може да е до {1} символа.")]
    [Display(Name = "Адрес")]
    public string Address { get; set; } = "";

    [Phone(ErrorMessage = "Невалиден телефонен номер.")]
    [StringLength(20, ErrorMessage = "Телефонът може да е до {1} символа.")]
    [Display(Name = "Телефон")]
    public string? Phone { get; set; }

    [EmailAddress(ErrorMessage = "Невалиден имейл адрес.")]
    [StringLength(100, ErrorMessage = "Имейлът може да е до {1} символа.")]
    [Display(Name = "Имейл за контакт")]
    public string? Email { get; set; }

    [HttpsUrl]
    [StringLength(500, ErrorMessage = "Адресът може да е до {1} символа.")]
    [Display(Name = "Лого (адрес на изображение)")]
    public string? LogoUrl { get; set; }

    // Само администраторът избира управителя. За управител полето се попълва автоматично.
    [Display(Name = "Управител")]
    public string? ManagerId { get; set; }

    [ValidateNever]
    public IReadOnlyList<SelectListItem> Managers { get; set; } = [];

    [ValidateNever]
    public IReadOnlyList<string> Cities { get; set; } = [];
}

public class ManageInstructorItem
{
    public int Id { get; init; }
    public string FullName { get; init; } = "";
    public string? PhotoUrl { get; init; }
    public string? Bio { get; init; }
    public int SchoolId { get; init; }
    public string SchoolName { get; init; } = "";
    public int CourseCount { get; init; }
}

public class InstructorIndexViewModel
{
    public int? SchoolId { get; init; }
    public IReadOnlyList<SelectListItem> Schools { get; init; } = [];
    public IReadOnlyList<ManageInstructorItem> Instructors { get; init; } = [];
}

public class InstructorFormModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Изберете школа.")]
    [Display(Name = "Школа")]
    public int? SchoolId { get; set; }

    [Required(ErrorMessage = "Въведете име.")]
    [StringLength(50, ErrorMessage = "Името може да е до {1} символа.")]
    [Display(Name = "Име")]
    public string FirstName { get; set; } = "";

    [Required(ErrorMessage = "Въведете фамилия.")]
    [StringLength(50, ErrorMessage = "Фамилията може да е до {1} символа.")]
    [Display(Name = "Фамилия")]
    public string LastName { get; set; } = "";

    [StringLength(1000, ErrorMessage = "Описанието може да е до {1} символа.")]
    [Display(Name = "Кратко представяне")]
    public string? Bio { get; set; }

    [HttpsUrl]
    [StringLength(500, ErrorMessage = "Адресът може да е до {1} символа.")]
    [Display(Name = "Снимка (адрес на изображение)")]
    public string? PhotoUrl { get; set; }

    [ValidateNever]
    public IReadOnlyList<SelectListItem> Schools { get; set; } = [];
}

public class ManageCourseItem
{
    public int Id { get; init; }
    public string Title { get; init; } = "";
    public int SchoolId { get; init; }
    public string SchoolName { get; init; } = "";
    public int StyleId { get; init; }
    public string StyleName { get; init; } = "";
    public string InstructorName { get; init; } = "";
    public SkillLevel Level { get; init; }
    public decimal MonthlyPrice { get; init; }
    public int Capacity { get; init; }
    public int ApprovedCount { get; init; }
    public int PendingCount { get; init; }
    public int SessionCount { get; init; }
    public bool IsActive { get; init; }
}

public class CourseManageIndexViewModel
{
    public int? SchoolId { get; init; }
    public IReadOnlyList<SelectListItem> Schools { get; init; } = [];
    public IReadOnlyList<ManageCourseItem> Courses { get; init; } = [];
}

// Инструктор в падащото меню на формата за курс (с номера на школата му).
public record InstructorOption(int Id, string FullName, int SchoolId, string SchoolName);

public class CourseFormModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Изберете школа.")]
    [Display(Name = "Школа")]
    public int? SchoolId { get; set; }

    [Required(ErrorMessage = "Въведете име на курса.")]
    [StringLength(100, ErrorMessage = "Името може да е до {1} символа.")]
    [Display(Name = "Име на курса")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Въведете описание.")]
    [StringLength(2000, MinimumLength = 20, ErrorMessage = "Описанието трябва да е между {2} и {1} символа.")]
    [Display(Name = "Описание")]
    public string Description { get; set; } = "";

    [Required(ErrorMessage = "Изберете танцов стил.")]
    [Display(Name = "Танцов стил")]
    public int? DanceStyleId { get; set; }

    [Required(ErrorMessage = "Изберете инструктор.")]
    [Display(Name = "Инструктор")]
    public int? InstructorId { get; set; }

    [Display(Name = "Ниво")]
    public SkillLevel Level { get; set; } = SkillLevel.Beginner;

    [Required(ErrorMessage = "Въведете месечна такса.")]
    [Range(typeof(decimal), "0", "10000", ErrorMessage = "Таксата трябва да е между {1} и {2} €.")]
    [Display(Name = "Месечна такса (€)")]
    public decimal? MonthlyPrice { get; set; }

    [Required(ErrorMessage = "Въведете брой места.")]
    [Range(1, 200, ErrorMessage = "Местата трябва да са между {1} и {2}.")]
    [Display(Name = "Брой места")]
    public int? Capacity { get; set; }

    [Display(Name = "Активен (видим в каталога и приема заявки)")]
    public bool IsActive { get; set; } = true;

    [ValidateNever]
    public IReadOnlyList<SelectListItem> Schools { get; set; } = [];

    [ValidateNever]
    public IReadOnlyList<SelectListItem> Styles { get; set; } = [];

    [ValidateNever]
    public IReadOnlyList<InstructorOption> Instructors { get; set; } = [];
}

public class SessionRow
{
    public int Id { get; init; }
    public DayOfWeek DayOfWeek { get; init; }
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
}

public class SessionFormModel
{
    [Required(ErrorMessage = "Изберете ден.")]
    [Display(Name = "Ден")]
    public DayOfWeek? DayOfWeek { get; set; }

    [Required(ErrorMessage = "Въведете начален час.")]
    [Display(Name = "Начало")]
    public TimeOnly? StartTime { get; set; }

    [Required(ErrorMessage = "Въведете краен час.")]
    [Display(Name = "Край")]
    public TimeOnly? EndTime { get; set; }
}

public class CourseScheduleViewModel
{
    public ManageCourseItem Course { get; init; } = new();
    public IReadOnlyList<SessionRow> Sessions { get; init; } = [];
    public SessionFormModel NewSession { get; init; } = new();
}

public class CourseStudentsViewModel
{
    public ManageCourseItem Course { get; init; } = new();
    public IReadOnlyList<EnrollmentRequestItem> Requests { get; init; } = [];
}

public class EnrollmentIndexViewModel
{
    public EnrollmentStatus? Status { get; init; }
    public int? SchoolId { get; init; }
    public IReadOnlyList<SelectListItem> Schools { get; init; } = [];
    public IReadOnlyList<EnrollmentRequestItem> Requests { get; init; } = [];
    public IReadOnlyDictionary<EnrollmentStatus, int> Counts { get; init; } = new Dictionary<EnrollmentStatus, int>();
}
