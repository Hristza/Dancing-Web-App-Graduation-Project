namespace DancingWebApp.Data;

// Имената на ролите в системата. Използват се в [Authorize(Roles = ...)] и при проверки.
public static class AppRoles
{
    public const string Administrator = "Administrator";
    public const string SchoolManager = "SchoolManager";
    public const string Student = "Student";

    // Роли с достъп до раздела „Управление“ (школи, инструктори, курсове, заявки).
    public const string AdministratorOrManager = Administrator + "," + SchoolManager;

    public static readonly string[] All = [Administrator, SchoolManager, Student];

    // Име на ролята на български за показване в интерфейса.
    public static string DisplayName(string role) => role switch
    {
        Administrator => "Администратор",
        SchoolManager => "Управител на школа",
        Student => "Курсист",
        _ => role
    };
}
