# Уеб приложение за школи по танци

Дипломен проект. Платформа, в която школите по танци публикуват курсовете и графика си,
а желаещите да танцуват ги намират и се записват онлайн.

- **Хранилище:** https://github.com/Hristza/Dancing-Web-App-Graduation-Project
- **Документация:** [docs/Documentation.docx](docs/Documentation.docx)
- **SQL скрипт на базата:** [docs/database/schema.sql](docs/database/schema.sql)

## Цел

Да се създаде уеб приложение, което събира школите по танци на едно място.
Посетителят сравнява курсове по град, стил и ниво и се записва без телефонни обаждания.
Школата вижда и одобрява записванията си на едно място.

## Планирани функционалности

| Функционалност | Етап | Състояние |
|---|---|---|
| Регистрация и вход, три роли (администратор, управител на школа, курсист) | 1–2 | Вход и роли: готови. Разширена регистрация: предстои |
| Каталог на школите с подробна страница | 3 | Предстои |
| Каталог на курсовете с филтри по град, стил и ниво | 3 | Предстои |
| Управление на школи, инструктори и курсове | 3 | Предстои |
| Седмичен график на курсовете | 4 | Предстои |
| Записване в курс, проверка за свободни места, одобряване от школата | 4 | Предстои |
| „Моите курсове“ с личен график | 4 | Предстои |
| Административен панел | 2 | Предстои |
| Адаптивен дизайн и тестове | 5 | Предстои |

Допълнително, ако остане време: отзиви, снимки, известия по имейл, карта, присъствия.

## Технологии

- C# и .NET 10, ASP.NET Core MVC
- ASP.NET Core Identity (потребители и роли)
- Entity Framework Core 10 (Code First, миграции)
- Microsoft SQL Server (LocalDB за разработка)
- Bootstrap 5

## База данни

```mermaid
erDiagram
    AspNetUsers ||--o{ DanceSchools : "управлява"
    AspNetUsers ||--o{ Enrollments : "записва се"
    DanceSchools ||--o{ Instructors : "има"
    DanceSchools ||--o{ Courses : "предлага"
    DanceStyles ||--o{ Courses : "стил на"
    Instructors ||--o{ Courses : "води"
    Courses ||--o{ CourseSessions : "график"
    Courses ||--o{ Enrollments : "има"

    AspNetUsers {
        string Id PK
        string Email
        string FirstName
        string LastName
        datetime RegisteredOn
    }
    DanceSchools {
        int Id PK
        string Name
        string Description
        string City
        string Address
        string Phone
        string Email
        string ManagerId FK
    }
    DanceStyles {
        int Id PK
        string Name "уникално"
        string Description
    }
    Instructors {
        int Id PK
        string FirstName
        string LastName
        string Bio
        int DanceSchoolId FK
    }
    Courses {
        int Id PK
        string Title
        int Level
        decimal MonthlyPrice
        int Capacity
        bool IsActive
        int DanceSchoolId FK
        int DanceStyleId FK
        int InstructorId FK
    }
    CourseSessions {
        int Id PK
        int DayOfWeek
        time StartTime
        time EndTime
        int CourseId FK
    }
    Enrollments {
        string StudentId PK,FK
        int CourseId PK,FK
        datetime EnrolledOn
        int Status
    }
```

При първото създаване базата получава трите роли и седем танцови стила.

## Структура

```
DancingWebApp.slnx
docs/                         документация и SQL скрипт
src/DancingWebApp/
  Data/Entities/              таблиците като C# класове
  Data/Enums/                 ниво на курса, статус на записване
  Data/Migrations/            миграции на EF Core
  Data/ApplicationDbContext.cs  ключове, връзки, начални данни
  Controllers/  Views/  Areas/Identity/  wwwroot/
```

## Стартиране

Нужни са .NET 10 SDK и SQL Server LocalDB (идва с Visual Studio).

```bash
dotnet tool restore
dotnet ef database update --project src/DancingWebApp
dotnet run --project src/DancingWebApp
```
