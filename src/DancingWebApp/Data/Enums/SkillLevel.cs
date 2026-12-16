using System.ComponentModel.DataAnnotations;

namespace DancingWebApp.Data.Enums;

// Ниво на курса. Display.Name се показва в падащите менюта.
public enum SkillLevel
{
    [Display(Name = "Начинаещи")]
    Beginner = 1,

    [Display(Name = "Средно ниво")]
    Intermediate = 2,

    [Display(Name = "Напреднали")]
    Advanced = 3,

    [Display(Name = "Всички нива")]
    AllLevels = 4
}
