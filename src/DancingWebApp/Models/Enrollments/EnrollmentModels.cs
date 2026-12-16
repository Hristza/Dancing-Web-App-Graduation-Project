using DancingWebApp.Data.Enums;
using DancingWebApp.Models.Catalog;

namespace DancingWebApp.Models.Enrollments;

// Записване, както го вижда курсистът („Моите курсове“).
public class MyEnrollmentItem
{
    public int CourseId { get; init; }
    public string CourseTitle { get; init; } = "";
    public bool CourseIsActive { get; init; }
    public int SchoolId { get; init; }
    public string SchoolName { get; init; } = "";
    public string City { get; init; } = "";
    public string Address { get; init; } = "";
    public int StyleId { get; init; }
    public string StyleName { get; init; } = "";
    public SkillLevel Level { get; init; }
    public string InstructorName { get; init; } = "";
    public decimal MonthlyPrice { get; init; }
    public EnrollmentStatus Status { get; init; }
    public DateTime EnrolledOn { get; init; }
    public DateTime? StatusChangedOn { get; init; }
    public string? Message { get; init; }
    public IReadOnlyList<SessionItem> Sessions { get; set; } = [];

    public bool CanCancel => Status is EnrollmentStatus.Pending or EnrollmentStatus.Approved;
}

// Едно занятие в личния седмичен график на курсиста.
public record ScheduleEntry(
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int CourseId,
    string CourseTitle,
    string SchoolName,
    string Address,
    int StyleId,
    string StyleName);

// Заявка за записване, както я вижда управителят на школата.
public class EnrollmentRequestItem
{
    public string StudentId { get; init; } = "";
    public string StudentName { get; init; } = "";
    public string StudentEmail { get; init; } = "";
    public string? StudentPhone { get; init; }
    public int CourseId { get; init; }
    public string CourseTitle { get; init; } = "";
    public int SchoolId { get; init; }
    public string SchoolName { get; init; } = "";
    public int Capacity { get; init; }
    public int ApprovedCount { get; init; }
    public EnrollmentStatus Status { get; init; }
    public DateTime EnrolledOn { get; init; }
    public DateTime? StatusChangedOn { get; init; }
    public string? Message { get; init; }

    public bool CourseIsFull => ApprovedCount >= Capacity;
}

// Страница „Моите курсове“.
public class MyCoursesViewModel
{
    public IReadOnlyList<MyEnrollmentItem> Enrollments { get; init; } = [];
    public IReadOnlyList<ScheduleEntry> Schedule { get; init; } = [];
    public DayOfWeek Today { get; init; }

    public IEnumerable<MyEnrollmentItem> Approved => Enrollments.Where(e => e.Status == EnrollmentStatus.Approved);
    public IEnumerable<MyEnrollmentItem> Pending => Enrollments.Where(e => e.Status == EnrollmentStatus.Pending);
    public IEnumerable<MyEnrollmentItem> History =>
        Enrollments.Where(e => e.Status is EnrollmentStatus.Rejected or EnrollmentStatus.Cancelled);
}
