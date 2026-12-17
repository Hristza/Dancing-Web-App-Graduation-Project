using System.ComponentModel.DataAnnotations;

namespace DancingWebApp.Models.Account;

// Модели на формите за вход, регистрация, профил и смяна на парола.
// Съобщенията за грешки са на български и се показват както в браузъра, така и от сървъра.

public class LoginViewModel
{
    [Required(ErrorMessage = "Въведете имейл.")]
    [EmailAddress(ErrorMessage = "Невалиден имейл адрес.")]
    [Display(Name = "Имейл")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Въведете парола.")]
    [DataType(DataType.Password)]
    [Display(Name = "Парола")]
    public string Password { get; set; } = "";

    [Display(Name = "Запомни ме")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Въведете име.")]
    [StringLength(50, ErrorMessage = "Името може да е до {1} символа.")]
    [Display(Name = "Име")]
    public string FirstName { get; set; } = "";

    [Required(ErrorMessage = "Въведете фамилия.")]
    [StringLength(50, ErrorMessage = "Фамилията може да е до {1} символа.")]
    [Display(Name = "Фамилия")]
    public string LastName { get; set; } = "";

    [Required(ErrorMessage = "Въведете имейл.")]
    [EmailAddress(ErrorMessage = "Невалиден имейл адрес.")]
    [StringLength(100, ErrorMessage = "Имейлът може да е до {1} символа.")]
    [Display(Name = "Имейл")]
    public string Email { get; set; } = "";

    [Phone(ErrorMessage = "Невалиден телефонен номер.")]
    [StringLength(20, ErrorMessage = "Телефонът може да е до {1} символа.")]
    [Display(Name = "Телефон (по желание)")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Въведете парола.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Паролата трябва да е поне {2} символа.")]
    [DataType(DataType.Password)]
    [Display(Name = "Парола")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Повторете паролата.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Паролите не съвпадат.")]
    [Display(Name = "Повторете паролата")]
    public string ConfirmPassword { get; set; } = "";

    [Display(Name = "Съгласен/съгласна съм с политиката за поверителност")]
    public bool AcceptPrivacy { get; set; }

    public string? ReturnUrl { get; set; }
}

public class ProfileViewModel
{
    [Required(ErrorMessage = "Въведете име.")]
    [StringLength(50, ErrorMessage = "Името може да е до {1} символа.")]
    [Display(Name = "Име")]
    public string FirstName { get; set; } = "";

    [Required(ErrorMessage = "Въведете фамилия.")]
    [StringLength(50, ErrorMessage = "Фамилията може да е до {1} символа.")]
    [Display(Name = "Фамилия")]
    public string LastName { get; set; } = "";

    [Phone(ErrorMessage = "Невалиден телефонен номер.")]
    [StringLength(20, ErrorMessage = "Телефонът може да е до {1} символа.")]
    [Display(Name = "Телефон")]
    public string? PhoneNumber { get; set; }

    // Само за показване – не се приемат от формата.
    public string Email { get; set; } = "";
    public DateTime RegisteredOn { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = [];
    public int ActiveEnrollments { get; set; }
    public int ManagedSchools { get; set; }
}

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Въведете текущата парола.")]
    [DataType(DataType.Password)]
    [Display(Name = "Текуща парола")]
    public string CurrentPassword { get; set; } = "";

    [Required(ErrorMessage = "Въведете нова парола.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Паролата трябва да е поне {2} символа.")]
    [DataType(DataType.Password)]
    [Display(Name = "Нова парола")]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Повторете новата парола.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Паролите не съвпадат.")]
    [Display(Name = "Повторете новата парола")]
    public string ConfirmPassword { get; set; } = "";
}
