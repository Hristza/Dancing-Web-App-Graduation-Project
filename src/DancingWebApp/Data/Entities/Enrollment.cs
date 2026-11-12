using DancingWebApp.Data.Enums;

namespace DancingWebApp.Data.Entities;

// Записване на курсист в курс. Ключът е (StudentId, CourseId), за да няма двойно записване.
public class Enrollment
{
    public string StudentId { get; set; } = null!;
    public ApplicationUser Student { get; set; } = null!;

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public DateTime EnrolledOn { get; set; } = DateTime.UtcNow;

    public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Pending;
}
