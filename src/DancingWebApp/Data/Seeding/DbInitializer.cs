using DancingWebApp.Data.Entities;
using DancingWebApp.Data.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DancingWebApp.Data.Seeding;

// Създава базата данни при стартиране и добавя начални данни.
//  - SQL Server: прилагат се миграциите (историята на промените по схемата).
//  - SQLite (тестове и демонстрация): базата се създава директно по модела.
// Ролите и танцовите стилове идват от миграцията. Тук се добавят:
//  - администратор от настройките Seed:AdminEmail и Seed:AdminPassword (ако са зададени);
//  - демонстрационни школи, курсове и тестови потребители, ако Seed:DemoData = true.
public static class DbInitializer
{
    // Паролите на тестовите профили са публични и служат само за демонстрация.
    public const string DemoAdminEmail = "admin@example.com";
    public const string DemoAdminPassword = "Admin123!";
    public const string DemoManagerPassword = "Manager123!";
    public const string DemoStudentPassword = "Student123!";

    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        if (db.Database.IsSqlite())
        {
            // Папката за файла на SQLite базата (напр. App_Data) трябва да съществува.
            var dataSource = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(db.Database.GetConnectionString()).DataSource;
            var folder = Path.GetDirectoryName(Path.GetFullPath(dataSource));
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }
            await db.Database.EnsureCreatedAsync();
        }
        else
        {
            await db.Database.MigrateAsync();
        }

        var adminEmail = configuration["Seed:AdminEmail"];
        var adminPassword = configuration["Seed:AdminPassword"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            await EnsureUserAsync(userManager, adminEmail, adminPassword, "Главен", "Администратор", AppRoles.Administrator);
        }

        if (configuration.GetValue<bool>("Seed:DemoData") && !await db.DanceSchools.AnyAsync())
        {
            await SeedDemoDataAsync(db, userManager);
            logger.LogInformation("Добавени са демонстрационни данни и тестови профили.");
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager, string email, string password,
        string firstName, string lastName, params string[] roles)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName
            };
            var created = await userManager.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Потребителят {email} не беше създаден: {string.Join("; ", created.Errors.Select(e => e.Description))}");
            }
        }

        foreach (var role in roles)
        {
            if (!await userManager.IsInRoleAsync(user, role))
            {
                await userManager.AddToRoleAsync(user, role);
            }
        }
        return user;
    }

    private static async Task SeedDemoDataAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        await EnsureUserAsync(userManager, DemoAdminEmail, DemoAdminPassword, "Анна", "Георгиева", AppRoles.Administrator);

        var maria = await EnsureUserAsync(userManager, "maria.petrova@example.com", DemoManagerPassword, "Мария", "Петрова", AppRoles.SchoolManager);
        var georgi = await EnsureUserAsync(userManager, "georgi.ivanov@example.com", DemoManagerPassword, "Георги", "Иванов", AppRoles.SchoolManager);

        var ivan = await EnsureUserAsync(userManager, "ivan.stoyanov@example.com", DemoStudentPassword, "Иван", "Стоянов", AppRoles.Student);
        var elena = await EnsureUserAsync(userManager, "elena.dimitrova@example.com", DemoStudentPassword, "Елена", "Димитрова", AppRoles.Student);
        var nikolay = await EnsureUserAsync(userManager, "nikolay.kolev@example.com", DemoStudentPassword, "Николай", "Колев", AppRoles.Student);

        // ---------- Школи ----------
        var latino = new DanceSchool
        {
            Name = "Латино Ритъм",
            Description = "Школа за латино танци в центъра на София. Групи за начинаещи и напреднали по салса и бачата, социални партита всеки месец.",
            City = "София",
            Address = "ул. „Граф Игнатиев“ 15, ет. 2",
            Phone = "+359 888 100 200",
            Email = "latino-ritam@example.com",
            Manager = maria
        };
        var arabesque = new DanceSchool
        {
            Name = "Студио „Арабеск“",
            Description = "Студио за класически балет и съвременен танц за деца и възрастни. Подготовка за сцена и конкурси.",
            City = "София",
            Address = "ул. „Шипка“ 8",
            Phone = "+359 888 300 400",
            Email = "arabesque@example.com",
            Manager = maria
        };
        var urban = new DanceSchool
        {
            Name = "Urban Moves Studio",
            Description = "Хип-хоп и улични стилове в Пловдив. Тренировки за всички възрасти и участие в battle-и.",
            City = "Пловдив",
            Address = "бул. „Руски“ 52",
            Phone = "+359 888 500 600",
            Email = "urban-moves@example.com",
            Manager = georgi
        };
        var horo = new DanceSchool
        {
            Name = "Фолклорен клуб „Хоро“",
            Description = "Български народни танци за любители. Хора и ръченици от всички фолклорни области, участия в събори.",
            City = "Варна",
            Address = "ул. „Преслав“ 30",
            Phone = "+359 888 700 800",
            Email = "horo-varna@example.com",
            Manager = georgi
        };
        var dancesport = new DanceSchool
        {
            Name = "Спортен клуб „Грация“",
            Description = "Спортни танци – стандартни и латиноамерикански. Подготовка на състезателни двойки.",
            City = "Бургас",
            Address = "ул. „Александровска“ 44",
            Phone = "+359 888 900 100",
            Email = "gracia-burgas@example.com",
            Manager = georgi
        };
        db.DanceSchools.AddRange(latino, arabesque, urban, horo, dancesport);

        // ---------- Инструктори ----------
        Instructor Instructor(DanceSchool school, string first, string last, string bio) =>
            new() { DanceSchool = school, FirstName = first, LastName = last, Bio = bio };

        var carlos = Instructor(latino, "Карлос", "Мендес", "Роден в Хавана, танцува салса от дете. Над 12 години опит като инструктор.");
        var desislava = Instructor(latino, "Десислава", "Николова", "Шампионка на България по бачата за 2024 г.");
        var viktoria = Instructor(arabesque, "Виктория", "Ангелова", "Бивша солистка в Софийската опера и балет.");
        var kalin = Instructor(arabesque, "Калин", "Тодоров", "Хореограф на съвременни спектакли и фестивали.");
        var alex = Instructor(urban, "Алекс", "Петков", "Хип-хоп хореограф, участник в международни battle-и.");
        var simona = Instructor(urban, "Симона", "Маринова", "Преподава хип-хоп за деца и тийнейджъри.");
        var petar = Instructor(horo, "Петър", "Христов", "Ръководител на танцов ансамбъл с 20 години сценичен опит.");
        var ralitsa = Instructor(dancesport, "Ралица", "Василева", "Международен съдия по спортни танци.");
        db.Instructors.AddRange(carlos, desislava, viktoria, kalin, alex, simona, petar, ralitsa);

        // ---------- Курсове и седмичен график ----------
        var styles = await db.DanceStyles.ToDictionaryAsync(s => s.Name);

        Course Course(DanceSchool school, Instructor instructor, string style, string title, string description,
            SkillLevel level, decimal price, int capacity, params (DayOfWeek Day, string Start, string End)[] sessions)
        {
            var course = new Course
            {
                DanceSchool = school,
                Instructor = instructor,
                DanceStyle = styles[style],
                Title = title,
                Description = description,
                Level = level,
                MonthlyPrice = price,
                Capacity = capacity
            };
            foreach (var (day, start, end) in sessions)
            {
                course.Sessions.Add(new CourseSession
                {
                    DayOfWeek = day,
                    StartTime = TimeOnly.Parse(start),
                    EndTime = TimeOnly.Parse(end)
                });
            }
            db.Courses.Add(course);
            return course;
        }

        var salsaBeginners = Course(latino, carlos, "Салса", "Салса за начинаещи",
            "Основни стъпки, водене и следване, първи фигури. Не е нужен партньор – сменяме двойките по време на урока.",
            SkillLevel.Beginner, 60m, 20,
            (DayOfWeek.Tuesday, "19:00", "20:30"), (DayOfWeek.Thursday, "19:00", "20:30"));
        Course(latino, carlos, "Салса", "Салса – напреднали",
            "Сложни завъртания, шайни и музикалност. За танцьори с поне една година опит.",
            SkillLevel.Advanced, 75m, 16,
            (DayOfWeek.Monday, "20:00", "21:30"), (DayOfWeek.Wednesday, "20:00", "21:30"));
        var bachata = Course(latino, desislava, "Бачата", "Бачата сенсуал",
            "Плавни движения, вълни и работа в двойка. Подходящо след първите месеци танци.",
            SkillLevel.Intermediate, 65m, 3,
            (DayOfWeek.Tuesday, "20:45", "22:00"), (DayOfWeek.Friday, "19:30", "20:45"));
        var ballet = Course(arabesque, viktoria, "Класически балет", "Балет за възрастни",
            "Работа на станка, позиции и основни движения в спокойно темпо. Подходящо и за напълно начинаещи.",
            SkillLevel.Beginner, 70m, 12,
            (DayOfWeek.Monday, "18:00", "19:15"), (DayOfWeek.Wednesday, "18:00", "19:15"));
        Course(arabesque, viktoria, "Класически балет", "Детски балет (7–10 г.)",
            "Музикалност, координация и красива стойка чрез игри и танц.",
            SkillLevel.Beginner, 55m, 15,
            (DayOfWeek.Saturday, "10:00", "11:00"));
        Course(arabesque, kalin, "Съвременен танц", "Съвременен танц",
            "Импровизация, работа с пода и хореографии по съвременна музика.",
            SkillLevel.AllLevels, 65m, 18,
            (DayOfWeek.Thursday, "18:30", "20:00"));
        var hiphop = Course(urban, alex, "Хип-хоп", "Хип-хоп хореография",
            "Грув, изолации и нова хореография всяка седмица. Подходящо за тийнейджъри и възрастни.",
            SkillLevel.Intermediate, 50m, 25,
            (DayOfWeek.Monday, "19:00", "20:30"), (DayOfWeek.Thursday, "19:00", "20:30"));
        Course(urban, simona, "Хип-хоп", "Хип-хоп за деца",
            "Забавни тренировки за деца от 6 до 12 години. Ритъм, координация и увереност.",
            SkillLevel.Beginner, 40m, 20,
            (DayOfWeek.Wednesday, "17:00", "18:00"), (DayOfWeek.Saturday, "11:00", "12:00"));
        var folk = Course(horo, petar, "Български народни танци", "Народни хора за начинаещи",
            "Право хоро, ръченица, дайчово и още популярни хора. Весела атмосфера и много енергия.",
            SkillLevel.Beginner, 35m, 30,
            (DayOfWeek.Tuesday, "18:30", "20:00"));
        Course(horo, petar, "Български народни танци", "Народни танци – напреднали",
            "Сложни хора от Шопската и Северняшката област, подготовка за събори.",
            SkillLevel.Advanced, 40m, 25,
            (DayOfWeek.Thursday, "18:30", "20:00"), (DayOfWeek.Sunday, "17:00", "18:30"));
        var standard = Course(dancesport, ralitsa, "Спортни танци", "Стандартни танци за двойки",
            "Валс, танго, виенски валс, фокстрот и куик степ. Записване по двойки.",
            SkillLevel.AllLevels, 80m, 12,
            (DayOfWeek.Tuesday, "19:00", "20:30"), (DayOfWeek.Friday, "18:00", "19:30"));

        // ---------- Записвания ----------
        void Enroll(ApplicationUser student, Course course, EnrollmentStatus status, int daysAgo, string? message = null)
        {
            db.Enrollments.Add(new Enrollment
            {
                Student = student,
                Course = course,
                Status = status,
                Message = message,
                EnrolledOn = DateTime.UtcNow.AddDays(-daysAgo),
                StatusChangedOn = status == EnrollmentStatus.Pending ? null : DateTime.UtcNow.AddDays(-daysAgo + 1)
            });
        }

        Enroll(ivan, salsaBeginners, EnrollmentStatus.Approved, 20);
        Enroll(ivan, hiphop, EnrollmentStatus.Pending, 2, "Имам опит от училищния танцов състав.");
        Enroll(elena, ballet, EnrollmentStatus.Approved, 30);
        Enroll(elena, salsaBeginners, EnrollmentStatus.Approved, 18);
        Enroll(elena, bachata, EnrollmentStatus.Pending, 1, "Танцувам салса от една година.");
        Enroll(nikolay, folk, EnrollmentStatus.Approved, 12);
        Enroll(nikolay, bachata, EnrollmentStatus.Approved, 9);
        // „Бачата сенсуал“ има 3 места и 2 одобрени курсисти: остава 1 място, а Елена чака одобрение.
        Enroll(ivan, bachata, EnrollmentStatus.Approved, 7);
        Enroll(nikolay, standard, EnrollmentStatus.Rejected, 15, "Нямам партньор, но мога да намеря.");

        await db.SaveChangesAsync();
    }
}
