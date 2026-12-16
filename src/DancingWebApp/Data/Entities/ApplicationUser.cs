using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace DancingWebApp.Data.Entities;

// Потребител на системата: курсист, управител на школа или администратор.
// Имейлът, паролата (като хеш) и телефонът идват от базовия клас IdentityUser.
public class ApplicationUser : IdentityUser
{
    [Required, MaxLength(50)]
    public string FirstName { get; set; } = null!;

    [Required, MaxLength(50)]
    public string LastName { get; set; } = null!;

    public DateTime RegisteredOn { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public string FullName => $"{FirstName} {LastName}";

    public ICollection<DanceSchool> ManagedSchools { get; set; } = new List<DanceSchool>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}
