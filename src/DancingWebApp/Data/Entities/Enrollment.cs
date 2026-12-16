using System.ComponentModel.DataAnnotations;
using DancingWebApp.Data.Enums;

namespace DancingWebApp.Data.Entities;

// Записване на курсист в курс. Ключът е (StudentId, CourseId), за да няма двойно записване.
// Ако курсистът се откаже и после се запише отново, се използва същият ред със статус „Чакаща“.
public class Enrollment
{
    public string StudentId { get; set; } = null!;
    public ApplicationUser Student { get; set; } = null!;

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    // Кога е подадена (последната) заявка.
    public DateTime EnrolledOn { get; set; } = DateTime.UtcNow;

    public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Pending;

    // Кратко съобщение от курсиста към школата (по желание).
    [MaxLength(500)]
    public string? Message { get; set; }

    // Кога статусът е променен за последно (одобрение, отказ, отмяна).
    public DateTime? StatusChangedOn { get; set; }
}
