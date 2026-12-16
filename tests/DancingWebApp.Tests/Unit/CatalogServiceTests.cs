using DancingWebApp.Data.Enums;
using DancingWebApp.Models.Catalog;
using DancingWebApp.Services;
using DancingWebApp.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace DancingWebApp.Tests.Unit;

public class CatalogServiceTests : IDisposable
{
    private readonly TestDatabase database = new();
    private TestData data = null!;

    public void Dispose() => database.Dispose();

    // Каталог: 4 активни курса в 2 школи и един неактивен курс.
    private async Task SeedCatalogAsync()
    {
        await using var db = database.CreateContext();
        data = await TestData.SeedAsync(db);
        var salsa = await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса за начинаещи",
            capacity: 1, price: 60m, level: SkillLevel.Beginner, sessions: [(DayOfWeek.Monday, "19:00", "20:30")]);
        await TestData.AddCourseAsync(db, data.Latino, data.Carlos, TestData.Salsa, "Салса напреднали",
            price: 70m, level: SkillLevel.Advanced, sessions: [(DayOfWeek.Wednesday, "20:00", "21:30")]);
        await TestData.AddCourseAsync(db, data.Latino, data.Desislava, TestData.Bachata, "Бачата сенсуал",
            price: 55m, level: SkillLevel.AllLevels,
            sessions: [(DayOfWeek.Thursday, "19:00", "20:00"), (DayOfWeek.Tuesday, "19:00", "20:00")]);
        await TestData.AddCourseAsync(db, data.Urban, data.Alex, TestData.HipHop, "Хип-хоп хореография",
            price: 40m, level: SkillLevel.Intermediate, sessions: [(DayOfWeek.Monday, "18:00", "19:30")]);
        await TestData.AddCourseAsync(db, data.Urban, data.Alex, TestData.HipHop, "Закрит курс", isActive: false);
        await TestData.AddEnrollmentAsync(db, data.StudentIvan, salsa, EnrollmentStatus.Approved);
    }

    [Fact]
    public async Task SearchCourses_ShowsOnlyActiveCoursesSortedByTitle()
    {
        await SeedCatalogAsync();

        var result = await CreateService().SearchCoursesAsync(new CourseFilter());

        Assert.Equal(4, result.TotalCount);
        Assert.Equal(
            ["Бачата сенсуал", "Салса за начинаещи", "Салса напреднали", "Хип-хоп хореография"],
            result.Items.Select(c => c.Title));
    }

    [Theory]
    [InlineData("салса", 2)]          // малки букви на кирилица
    [InlineData("САЛСА", 2)]          // главни букви
    [InlineData("карлос мендес", 2)]  // пълното име на инструктора
    [InlineData("urban", 1)]          // името на школата
    [InlineData("бачата", 1)]         // името на стила
    [InlineData("няма такъв", 0)]
    public async Task SearchCourses_FindsTextIgnoringCase(string text, int expected)
    {
        await SeedCatalogAsync();

        var result = await CreateService().SearchCoursesAsync(new CourseFilter { Search = text });

        Assert.Equal(expected, result.TotalCount);
    }

    [Fact]
    public async Task SearchCourses_FiltersByCityStylePriceAndDay()
    {
        await SeedCatalogAsync();
        var service = CreateService();

        Assert.Equal(1, (await service.SearchCoursesAsync(new CourseFilter { City = "Пловдив" })).TotalCount);
        Assert.Equal(2, (await service.SearchCoursesAsync(new CourseFilter { StyleId = TestData.Salsa })).TotalCount);
        Assert.Equal(2, (await service.SearchCoursesAsync(new CourseFilter { MaxPrice = 55m })).TotalCount);
        Assert.Equal(2, (await service.SearchCoursesAsync(new CourseFilter { Day = DayOfWeek.Monday })).TotalCount);
        Assert.Equal(1, (await service.SearchCoursesAsync(new CourseFilter { SchoolId = data.Urban.Id })).TotalCount);
    }

    [Fact]
    public async Task SearchCourses_LevelFilterIncludesCoursesForAllLevels()
    {
        await SeedCatalogAsync();

        var result = await CreateService().SearchCoursesAsync(new CourseFilter { Level = SkillLevel.Beginner });

        Assert.Equal(["Бачата сенсуал", "Салса за начинаещи"], result.Items.Select(c => c.Title));
    }

    [Fact]
    public async Task SearchCourses_OnlyAvailableHidesFullCourses()
    {
        await SeedCatalogAsync();

        var result = await CreateService().SearchCoursesAsync(new CourseFilter { OnlyAvailable = true });

        Assert.Equal(3, result.TotalCount);
        Assert.DoesNotContain(result.Items, c => c.Title == "Салса за начинаещи");
    }

    [Fact]
    public async Task SearchCourses_SortsByPrice()
    {
        await SeedCatalogAsync();
        var service = CreateService();

        var cheapest = await service.SearchCoursesAsync(new CourseFilter { Sort = CourseSort.PriceAscending });
        var priciest = await service.SearchCoursesAsync(new CourseFilter { Sort = CourseSort.PriceDescending });

        Assert.Equal([40m, 55m, 60m, 70m], cheapest.Items.Select(c => c.MonthlyPrice));
        Assert.Equal([70m, 60m, 55m, 40m], priciest.Items.Select(c => c.MonthlyPrice));
    }

    [Fact]
    public async Task SearchCourses_PagesResultsAndClampsPageNumber()
    {
        await SeedCatalogAsync();
        var service = CreateService();

        var second = await service.SearchCoursesAsync(new CourseFilter { PageSize = 3, Page = 2 });
        var tooFar = await service.SearchCoursesAsync(new CourseFilter { PageSize = 3, Page = 99 });
        var hugePage = await service.SearchCoursesAsync(new CourseFilter { PageSize = 10_000 });

        Assert.Equal(2, second.TotalPages);
        Assert.Equal(["Хип-хоп хореография"], second.Items.Select(c => c.Title));
        Assert.Equal(2, tooFar.Page);
        Assert.Equal(CatalogService.MaxPageSize, hugePage.PageSize);
    }

    [Fact]
    public async Task SearchCourses_CountsFreeSpotsAndSortsSessionsFromMonday()
    {
        await SeedCatalogAsync();

        var result = await CreateService().SearchCoursesAsync(new CourseFilter());

        var salsa = result.Items.Single(c => c.Title == "Салса за начинаещи");
        Assert.True(salsa.IsFull);
        Assert.Equal(0, salsa.FreeSpots);
        Assert.Equal(100, salsa.OccupancyPercent);
        var bachata = result.Items.Single(c => c.Title == "Бачата сенсуал");
        Assert.Equal([DayOfWeek.Tuesday, DayOfWeek.Thursday], bachata.Sessions.Select(s => s.DayOfWeek));
    }

    [Fact]
    public async Task GetCourse_HidesInactiveCourseUnlessRequested()
    {
        await SeedCatalogAsync();
        var service = CreateService();
        await using var db = database.CreateContext();
        var inactiveId = await db.Courses.Where(c => c.Title == "Закрит курс").Select(c => c.Id).SingleAsync();

        Assert.Null(await service.GetCourseAsync(inactiveId));
        var course = await service.GetCourseAsync(inactiveId, includeInactive: true);
        Assert.NotNull(course);
        Assert.False(course.IsActive);
        Assert.Equal("Алекс Николов", course.InstructorName);
        Assert.Null(await service.GetCourseAsync(999, includeInactive: true));
    }

    [Fact]
    public async Task SearchSchools_ReturnsStylesOfActiveCourses()
    {
        await SeedCatalogAsync();
        var service = CreateService();

        var all = await service.SearchSchoolsAsync(null, null);
        var found = await service.SearchSchoolsAsync("ЛАТИНО", null);
        var inCity = await service.SearchSchoolsAsync(null, "Пловдив");

        Assert.Equal(2, all.Count);
        Assert.Equal(["Бачата", "Салса"], all.Single(s => s.Name == "Латино Ритъм").Styles);
        Assert.Equal(["Хип-хоп"], all.Single(s => s.Name == "Urban Moves").Styles);
        Assert.Equal(["Латино Ритъм"], found.Select(s => s.Name));
        Assert.Equal(["Urban Moves"], inCity.Select(s => s.Name));
    }

    [Fact]
    public async Task GetSchool_ReturnsInstructorsAndActiveCourses()
    {
        await SeedCatalogAsync();

        var school = await CreateService().GetSchoolAsync(data.Urban.Id);

        Assert.NotNull(school);
        Assert.Equal("Георги Иванов", school.ManagerName);
        Assert.Equal(["Хип-хоп хореография"], school.Courses.Select(c => c.Title));
        Assert.Equal(1, school.CourseCount);
        Assert.Equal(["Алекс Николов"], school.Instructors.Select(i => i.FullName));
        Assert.Null(await CreateService().GetSchoolAsync(999));
    }

    [Fact]
    public async Task GetStatsCitiesAndStyles_SummarizeCatalog()
    {
        await SeedCatalogAsync();
        var service = CreateService();

        var stats = await service.GetStatsAsync();
        var cities = await service.GetCitiesAsync();
        var styles = await service.GetStylesAsync();

        Assert.Equal(2, stats.SchoolCount);
        Assert.Equal(4, stats.CourseCount);
        Assert.Equal(3, stats.InstructorCount);
        Assert.Equal(2, stats.CityCount);
        Assert.Equal(["Пловдив", "София"], cities);
        Assert.Equal(7, styles.Count);
        Assert.Equal(2, styles.Single(s => s.Id == TestData.Salsa).CourseCount);
        Assert.Equal(1, styles.Single(s => s.Id == TestData.HipHop).CourseCount);
    }

    private CatalogService CreateService() => new(database.CreateContext());
}
