using System.Globalization;
using DancingWebApp.Data.Enums;

namespace DancingWebApp.Infrastructure;

// Помощни методи за показване на данни на български: цени, дни, часове, нива и статуси.
public static class Display
{
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("bg-BG");

    private static readonly TimeZoneInfo SofiaTimeZone = FindSofiaTimeZone();

    // Дните от седмицата в реда, в който се използват в България (от понеделник).
    public static readonly DayOfWeek[] WeekDays =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    ];

    public static string Price(decimal value) => value.ToString("0.00", Culture) + " €";

    public static string Time(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

    public static string TimeRange(TimeOnly start, TimeOnly end) => $"{Time(start)} – {Time(end)}";

    // Поредност на деня, започвайки от понеделник = 0 (за сортиране).
    public static int DayOrder(DayOfWeek day) => ((int)day + 6) % 7;

    public static string DayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Понеделник",
        DayOfWeek.Tuesday => "Вторник",
        DayOfWeek.Wednesday => "Сряда",
        DayOfWeek.Thursday => "Четвъртък",
        DayOfWeek.Friday => "Петък",
        DayOfWeek.Saturday => "Събота",
        _ => "Неделя"
    };

    public static string DayShort(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Пн",
        DayOfWeek.Tuesday => "Вт",
        DayOfWeek.Wednesday => "Ср",
        DayOfWeek.Thursday => "Чт",
        DayOfWeek.Friday => "Пт",
        DayOfWeek.Saturday => "Сб",
        _ => "Нд"
    };

    public static string Level(SkillLevel level) => level switch
    {
        SkillLevel.Beginner => "Начинаещи",
        SkillLevel.Intermediate => "Средно ниво",
        SkillLevel.Advanced => "Напреднали",
        _ => "Всички нива"
    };

    public static string LevelBadgeClass(SkillLevel level) => level switch
    {
        SkillLevel.Beginner => "badge-level-beginner",
        SkillLevel.Intermediate => "badge-level-intermediate",
        SkillLevel.Advanced => "badge-level-advanced",
        _ => "badge-level-all"
    };

    public static string Status(EnrollmentStatus status) => status switch
    {
        EnrollmentStatus.Pending => "Чакаща",
        EnrollmentStatus.Approved => "Одобрена",
        EnrollmentStatus.Rejected => "Отказана",
        _ => "Отменена"
    };

    public static string StatusBadgeClass(EnrollmentStatus status) => status switch
    {
        EnrollmentStatus.Pending => "text-bg-warning",
        EnrollmentStatus.Approved => "text-bg-success",
        EnrollmentStatus.Rejected => "text-bg-danger",
        _ => "text-bg-secondary"
    };

    public static string StatusIcon(EnrollmentStatus status) => status switch
    {
        EnrollmentStatus.Pending => "bi-hourglass-split",
        EnrollmentStatus.Approved => "bi-check-circle",
        EnrollmentStatus.Rejected => "bi-x-circle",
        _ => "bi-slash-circle"
    };

    // Всеки стил получава собствен цвят (1–7), който се използва в картите и графика.
    public static string StyleColorClass(int styleId) => $"style-color-{(Math.Abs(styleId - 1) % 7) + 1}";

    public static string StyleIcon(string styleName)
    {
        var name = styleName.ToLowerInvariant();
        if (name.Contains("балет")) return "bi-stars";
        if (name.Contains("хип") || name.Contains("улич")) return "bi-boombox";
        if (name.Contains("народ") || name.Contains("хоро")) return "bi-flower1";
        if (name.Contains("спорт")) return "bi-trophy";
        if (name.Contains("съвремен")) return "bi-wind";
        return "bi-music-note-beamed";
    }

    // Инициали за логото на школа без изображение (напр. „Латино Ритъм“ → „ЛР“).
    public static string Initials(string name)
    {
        var letters = name
            .Split([' ', '-', '„', '“', '"'], StringSplitOptions.RemoveEmptyEntries)
            .Where(w => char.IsLetter(w[0]))
            .Take(2)
            .Select(w => char.ToUpper(w[0], Culture));
        var result = string.Concat(letters);
        return result.Length > 0 ? result : "?";
    }

    // Датите се пазят в UTC и се показват в часовата зона на България.
    public static string LocalDateTime(DateTime utc) =>
        ToLocal(utc).ToString("dd.MM.yyyy, HH:mm", Culture);

    public static string LocalDate(DateTime utc) =>
        ToLocal(utc).ToString("dd.MM.yyyy", Culture);

    public static DateTime ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), SofiaTimeZone);

    // Правилна форма на думата според броя: 1 курс, 2 курса.
    public static string Plural(int count, string one, string many) => count == 1 ? $"1 {one}" : $"{count} {many}";

    private static TimeZoneInfo FindSofiaTimeZone()
    {
        foreach (var id in new[] { "Europe/Sofia", "FLE Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }
        return TimeZoneInfo.Utc;
    }
}
