using System.ComponentModel.DataAnnotations;
using DancingWebApp.Data.Enums;

namespace DancingWebApp.Data.Entities;

// Курс (група), в който курсистите могат да се запишат.
public class Course
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Title { get; set; } = null!;

    [Required, MaxLength(2000)]
    public string Description { get; set; } = null!;

    public SkillLevel Level { get; set; }

    // Месечна такса в евро.
    [Range(0, 10000)]
    public decimal MonthlyPrice { get; set; }

    [Range(1, 200)]
    public int Capacity { get; set; }

    public bool IsActive { get; set; } = true;

    public int DanceSchoolId { get; set; }
    public DanceSchool DanceSchool { get; set; } = null!;

    public int DanceStyleId { get; set; }
    public DanceStyle DanceStyle { get; set; } = null!;

    public int InstructorId { get; set; }
    public Instructor Instructor { get; set; } = null!;

    public ICollection<CourseSession> Sessions { get; set; } = new List<CourseSession>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}
