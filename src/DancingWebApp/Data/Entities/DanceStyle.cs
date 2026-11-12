using System.ComponentModel.DataAnnotations;

namespace DancingWebApp.Data.Entities;

// Танцов стил: салса, хип-хоп, балет и т.н.
public class DanceStyle
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string Name { get; set; } = null!;

    [MaxLength(500)]
    public string? Description { get; set; }

    public ICollection<Course> Courses { get; set; } = new List<Course>();
}
