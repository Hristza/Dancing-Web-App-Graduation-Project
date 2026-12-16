using DancingWebApp.Data.Enums;
using DancingWebApp.Infrastructure;

namespace DancingWebApp.Tests.Unit;

public class DisplayTests
{
    [Theory]
    [InlineData(45, "45,00 €")]
    [InlineData(49.5, "49,50 €")]
    [InlineData(0, "0,00 €")]
    public void Price_UsesBulgarianFormat(decimal value, string expected) =>
        Assert.Equal(expected, Display.Price(value));

    [Fact]
    public void TimeRange_UsesTwentyFourHourClock() =>
        Assert.Equal("09:00 – 20:30", Display.TimeRange(new TimeOnly(9, 0), new TimeOnly(20, 30)));

    [Fact]
    public void DayOrder_StartsTheWeekOnMonday()
    {
        var ordered = Enum.GetValues<DayOfWeek>().OrderBy(Display.DayOrder);

        Assert.Equal(Display.WeekDays, ordered);
        Assert.Equal(0, Display.DayOrder(DayOfWeek.Monday));
        Assert.Equal(6, Display.DayOrder(DayOfWeek.Sunday));
    }

    [Theory]
    [InlineData(DayOfWeek.Monday, "Понеделник", "Пн")]
    [InlineData(DayOfWeek.Thursday, "Четвъртък", "Чт")]
    [InlineData(DayOfWeek.Sunday, "Неделя", "Нд")]
    public void DayNames_AreInBulgarian(DayOfWeek day, string name, string shortName)
    {
        Assert.Equal(name, Display.DayName(day));
        Assert.Equal(shortName, Display.DayShort(day));
    }

    [Fact]
    public void LevelsAndStatuses_AreInBulgarian()
    {
        Assert.Equal("Начинаещи", Display.Level(SkillLevel.Beginner));
        Assert.Equal("Всички нива", Display.Level(SkillLevel.AllLevels));
        Assert.Equal("Чакаща", Display.Status(EnrollmentStatus.Pending));
        Assert.Equal("Отменена", Display.Status(EnrollmentStatus.Cancelled));
    }

    [Theory]
    [InlineData("Латино Ритъм", "ЛР")]
    [InlineData("Студио „Арабеск“", "СА")]
    [InlineData("Urban Moves Studio", "UM")]
    [InlineData("хип-хоп", "ХХ")]
    [InlineData("123", "?")]
    public void Initials_TakesFirstLettersOfFirstTwoWords(string name, string expected) =>
        Assert.Equal(expected, Display.Initials(name));

    [Theory]
    [InlineData(1, "1 курс")]
    [InlineData(0, "0 курса")]
    [InlineData(5, "5 курса")]
    public void Plural_ChoosesSingularOnlyForOne(int count, string expected) =>
        Assert.Equal(expected, Display.Plural(count, "курс", "курса"));

    [Fact]
    public void LocalDateTime_ConvertsUtcToBulgarianTime()
    {
        // Зимно време (UTC+2) и лятно време (UTC+3).
        Assert.Equal("15.01.2027, 12:00", Display.LocalDateTime(new DateTime(2027, 1, 15, 10, 0, 0, DateTimeKind.Utc)));
        Assert.Equal("15.07.2027, 13:00", Display.LocalDateTime(new DateTime(2027, 7, 15, 10, 0, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public void StyleColorClass_CyclesThroughSevenColors()
    {
        Assert.Equal("style-color-1", Display.StyleColorClass(1));
        Assert.Equal("style-color-7", Display.StyleColorClass(7));
        Assert.Equal("style-color-1", Display.StyleColorClass(8));
    }
}
