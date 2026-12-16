using Microsoft.AspNetCore.Identity;

namespace DancingWebApp.Infrastructure;

// Съобщенията за грешки на ASP.NET Core Identity на български език.
public class BulgarianIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError() => Error(nameof(DefaultError), "Възникна неочаквана грешка.");
    public override IdentityError ConcurrencyFailure() => Error(nameof(ConcurrencyFailure), "Данните са променени от друг потребител. Опитайте отново.");
    public override IdentityError PasswordMismatch() => Error(nameof(PasswordMismatch), "Грешна парола.");
    public override IdentityError InvalidToken() => Error(nameof(InvalidToken), "Невалиден код за потвърждение.");
    public override IdentityError LoginAlreadyAssociated() => Error(nameof(LoginAlreadyAssociated), "Вече има потребител с този външен профил.");
    public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidUserName), $"Потребителското име „{userName}“ е невалидно.");
    public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), $"Имейлът „{email}“ е невалиден.");
    public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateUserName), $"Вече има регистриран потребител с имейл „{userName}“.");
    public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail), $"Вече има регистриран потребител с имейл „{email}“.");
    public override IdentityError InvalidRoleName(string? role) => Error(nameof(InvalidRoleName), $"Ролята „{role}“ е невалидна.");
    public override IdentityError DuplicateRoleName(string role) => Error(nameof(DuplicateRoleName), $"Ролята „{role}“ вече съществува.");
    public override IdentityError UserAlreadyHasPassword() => Error(nameof(UserAlreadyHasPassword), "Потребителят вече има парола.");
    public override IdentityError UserLockoutNotEnabled() => Error(nameof(UserLockoutNotEnabled), "Заключването не е разрешено за този потребител.");
    public override IdentityError UserAlreadyInRole(string role) => Error(nameof(UserAlreadyInRole), $"Потребителят вече има роля „{AppRolesName(role)}“.");
    public override IdentityError UserNotInRole(string role) => Error(nameof(UserNotInRole), $"Потребителят няма роля „{AppRolesName(role)}“.");
    public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), $"Паролата трябва да е поне {length} символа.");
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Error(nameof(PasswordRequiresUniqueChars), $"Паролата трябва да съдържа поне {uniqueChars} различни символа.");
    public override IdentityError PasswordRequiresNonAlphanumeric() => Error(nameof(PasswordRequiresNonAlphanumeric), "Паролата трябва да съдържа поне един специален символ.");
    public override IdentityError PasswordRequiresDigit() => Error(nameof(PasswordRequiresDigit), "Паролата трябва да съдържа поне една цифра.");
    public override IdentityError PasswordRequiresLower() => Error(nameof(PasswordRequiresLower), "Паролата трябва да съдържа поне една малка латинска буква.");
    public override IdentityError PasswordRequiresUpper() => Error(nameof(PasswordRequiresUpper), "Паролата трябва да съдържа поне една главна латинска буква.");

    private static IdentityError Error(string code, string description) => new() { Code = code, Description = description };

    private static string AppRolesName(string role) => Data.AppRoles.DisplayName(role);
}
