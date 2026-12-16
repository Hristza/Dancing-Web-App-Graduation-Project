using DancingWebApp.Data;
using DancingWebApp.Data.Entities;
using DancingWebApp.Data.Enums;

namespace DancingWebApp.Tests.Support;

// Малък набор от данни за тестовете на услугите:
//   школа „Латино Ритъм“ (София, управител Мария) с инструктори Карлос и Деси;
//   школа „Urban Moves“ (Пловдив, управител Георги) с инструктор Алекс;
//   трима курсисти.
// Танцовите стилове (1 = Салса, 2 = Бачата, 3 = Хип-хоп …) идват от модела на базата.
public sealed class TestData
{
    public const int Salsa = 1;
    public const int Bachata = 2;
    public const int HipHop = 3;

    public ApplicationUser ManagerMaria { get; } = User("manager-maria", "Мария", "Петрова");
    public ApplicationUser ManagerGeorgi { get; } = User("manager-georgi", "Георги", "Иванов");
    public ApplicationUser StudentIvan { get; } = User("student-ivan", "Иван", "Стоянов");
    public ApplicationUser StudentElena { get; } = User("student-elena", "Елена", "Димитрова");
    public ApplicationUser StudentNikolay { get; } = User("student-nikolay", "Николай", "Колев");

    public DanceSchool Latino { get; private set; } = null!;
    public DanceSchool Urban { get; private set; } = null!;
    public Instructor Carlos { get; private set; } = null!;
    public Instructor Desislava { get; private set; } = null!;
    public Instructor Alex { get; private set; } = null!;

    public static async Task<TestData> SeedAsync(ApplicationDbContext db)
    {
        var data = new TestData();
        db.Users.AddRange(data.ManagerMaria, data.ManagerGeorgi, data.StudentIvan, data.StudentElena, data.StudentNikolay);

        data.Latino = School("Латино Ритъм", "София", data.ManagerMaria);
        data.Urban = School("Urban Moves", "Пловдив", data.ManagerGeorgi);
        data.Carlos = new Instructor { DanceSchool = data.Latino, FirstName = "Карлос", LastName = "Мендес" };
        data.Desislava = new Instructor { DanceSchool = data.Latino, FirstName = "Десислава", LastName = "Маринова" };
        data.Alex = new Instructor { DanceSchool = data.Urban, FirstName = "Алекс", LastName = "Николов" };
        db.AddRange(data.Latino, data.Urban, data.Carlos, data.Desislava, data.Alex);

        await db.SaveChangesAsync();
        return data;
    }

    // Добавя курс с посочения график (напр. (DayOfWeek.Monday, "19:00", "20:30")).
    public static async Task<Course> AddCourseAsync(
        ApplicationDbContext db, DanceSchool school, Instructor instructor, int styleId, string title,
        int capacity = 10, decimal price = 50m, SkillLevel level = SkillLevel.Beginner, bool isActive = true,
        params (DayOfWeek Day, string Start, string End)[] sessions)
    {
        var course = new Course
        {
            DanceSchoolId = school.Id,
            InstructorId = instructor.Id,
            DanceStyleId = styleId,
            Title = title,
            Description = $"Описание на курса „{title}“.",
            Capacity = capacity,
            MonthlyPrice = price,
            Level = level,
            IsActive = isActive,
            Sessions = sessions
                .Select(s => new CourseSession
                {
                    DayOfWeek = s.Day,
                    StartTime = TimeOnly.Parse(s.Start),
                    EndTime = TimeOnly.Parse(s.End)
                })
                .ToList()
        };
        db.Courses.Add(course);
        await db.SaveChangesAsync();
        return course;
    }

    public static async Task AddEnrollmentAsync(
        ApplicationDbContext db, ApplicationUser student, Course course, EnrollmentStatus status)
    {
        db.Enrollments.Add(new Enrollment
        {
            StudentId = student.Id,
            CourseId = course.Id,
            Status = status,
            EnrolledOn = DateTime.UtcNow.AddDays(-1)
        });
        await db.SaveChangesAsync();
    }

    private static ApplicationUser User(string id, string firstName, string lastName) => new()
    {
        Id = id,
        UserName = $"{id}@example.com",
        NormalizedUserName = $"{id}@EXAMPLE.COM",
        Email = $"{id}@example.com",
        NormalizedEmail = $"{id}@EXAMPLE.COM",
        FirstName = firstName,
        LastName = lastName,
        SecurityStamp = Guid.NewGuid().ToString()
    };

    private static DanceSchool School(string name, string city, ApplicationUser manager) => new()
    {
        Name = name,
        City = city,
        Address = "ул. „Тестова“ 1",
        Description = $"Описание на школа „{name}“.",
        Manager = manager
    };
}
