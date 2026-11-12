using System.ComponentModel.DataAnnotations;

namespace DancingWebApp.Data.Entities;

// Инструктор, който преподава в дадена школа.
public class Instructor
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string FirstName { get; set; } = null!;

    [Required, MaxLength(50)]
    public string LastName { get; set; } = null!;

    [MaxLength(1000)]
    public string? Bio { get; set; }

    [MaxLength(500)]
    public string? PhotoUrl { get; set; }

    public int DanceSchoolId { get; set; }
    public DanceSchool DanceSchool { get; set; } = null!;

    public ICollection<Course> Courses { get; set; } = new List<Course>();
}
