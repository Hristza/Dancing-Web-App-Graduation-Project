using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace DancingWebApp.Data.Entities;

// Потребител на системата: курсист, управител на школа или администратор.
public class ApplicationUser : IdentityUser
{
    // Засега незадължителни: стандартната форма за регистрация не ги попълва.
    // На етап 2 формата ще се разшири и полетата ще станат задължителни.
    [MaxLength(50)]
    public string? FirstName { get; set; }

    [MaxLength(50)]
    public string? LastName { get; set; }

    public DateTime RegisteredOn { get; set; } = DateTime.UtcNow;

    public ICollection<DanceSchool> ManagedSchools { get; set; } = new List<DanceSchool>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}
