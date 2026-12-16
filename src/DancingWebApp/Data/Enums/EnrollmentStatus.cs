using System.ComponentModel.DataAnnotations;

namespace DancingWebApp.Data.Enums;

// Жизнен цикъл на заявка: Чакаща → Одобрена/Отказана; курсистът може да отмени Чакаща или Одобрена.
public enum EnrollmentStatus
{
    [Display(Name = "Чакаща")]
    Pending = 1,

    [Display(Name = "Одобрена")]
    Approved = 2,

    [Display(Name = "Отказана")]
    Rejected = 3,

    [Display(Name = "Отменена")]
    Cancelled = 4
}
