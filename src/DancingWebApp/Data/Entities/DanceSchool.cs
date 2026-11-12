using System.ComponentModel.DataAnnotations;

namespace DancingWebApp.Data.Entities;

// Школа по танци, която предлага курсове в платформата.
public class DanceSchool
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = null!;

    [Required, MaxLength(2000)]
    public string Description { get; set; } = null!;

    [Required, MaxLength(60)]
    public string City { get; set; } = null!;

    [Required, MaxLength(200)]
    public string Address { get; set; } = null!;

    [MaxLength(20)]
    public string? Phone { get; set; }

    [MaxLength(100), EmailAddress]
    public string? Email { get; set; }

    [MaxLength(500)]
    public string? LogoUrl { get; set; }

    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

    [Required]
    public string ManagerId { get; set; } = null!;
    public ApplicationUser Manager { get; set; } = null!;

    public ICollection<Instructor> Instructors { get; set; } = new List<Instructor>();
    public ICollection<Course> Courses { get; set; } = new List<Course>();
}
