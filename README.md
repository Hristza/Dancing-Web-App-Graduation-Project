# DanceHub – уеб приложение за школи по танци

[![CI](https://github.com/Hristza/Dancing-Web-App-Graduation-Project/actions/workflows/ci.yml/badge.svg)](https://github.com/Hristza/Dancing-Web-App-Graduation-Project/actions/workflows/ci.yml)

Дипломен проект на тема **„Уеб приложение за школи по танци“**.
DanceHub събира школите по танци на едно място: посетителите намират курс по стил, град,
ниво, ден и цена и подават заявка за записване онлайн, а школите обработват заявките и
поддържат курсовете и седмичния си график.

- **Хранилище:** https://github.com/Hristza/Dancing-Web-App-Graduation-Project
- **Документация:** [docs/Documentation.docx](docs/Documentation.docx)
- **SQL скрипт на базата:** [docs/database/schema.sql](docs/database/schema.sql)
- **Екранни снимки:** [docs/images](docs/images)

![Начална страница](docs/images/01-home.jpg)

## Предназначение и цел

Повечето школи по танци публикуват графика си като снимка в социалните мрежи и записват
курсисти по телефона. Курсистът трудно сравнява школи, а школата води записванията на ръка.

Целта на проекта е безплатна платформа на български език, в която:

- **посетителят** сравнява курсове от различни школи и вижда свободните места и графика;
- **курсистът** се записва с няколко клика и вижда личния си седмичен график;
- **управителят на школа** обработва заявките и поддържа курсовете, инструкторите и графика;
- **администраторът** управлява потребителите, ролите и танцовите стилове.

## Основни функционалности

| Част | Какво е реализирано |
|---|---|
| Публичен каталог | Начална страница с бързо търсене; курсове с филтри (текст, град, стил, ниво, ден, цена, свободни места), сортиране и страниране; страници на курс и школа; танцови стилове |
| Профил | Регистрация, вход, изход, „Запомни ме“, редакция на профила, смяна на парола, заключване след 5 грешни опита |
| Записване | Заявка със съобщение към школата, проверка за свободни места, отмяна и нова заявка, „Моите курсове“ с личен седмичен график |
| Управление на школа | Табло, школи, инструктори, курсове, седмичен график с проверка за застъпване и заетост на инструктора, списък с курсисти, одобряване и отказ на заявки |
| Администрация | Табло, потребители (търсене, роля, блокиране), танцови стилове |
| REST API | Публични данни за стилове, градове, школи и курсове; лични записвания и график на курсиста; описание OpenAPI на `/openapi/v1.json` |
| Качество | 178 автоматизирани теста, GitHub Actions със SQL Server 2022, интерфейс на български, адаптивен дизайн |

### Оставащи задачи (етап 3 и 4)

- [ ] Качване на снимки на школи и инструктори
- [ ] Известяване по имейл и възстановяване на забравена парола
- [ ] Отзиви за курсове и карта с местоположението на школата
- [ ] Публикуване на приложението на сървър в интернет
- [ ] Глава 3 и Глава 4 на документацията, заключение, презентация

## Технологии

| Технология | Използване |
|---|---|
| C#, .NET 10, ASP.NET Core MVC | Уеб приложение (контролери, Razor изгледи, области Manage и Admin) |
| ASP.NET Core Identity | Потребители, роли, пароли, заключване на профил |
| Entity Framework Core 10 | Достъп до данните, Code First миграции |
| Microsoft SQL Server / SQLite | База данни (SQLite – по избор, за бърза демонстрация) |
| Bootstrap 5, Bootstrap Icons, jQuery Validation | Адаптивен интерфейс и проверка на формите в браузъра |
| xUnit v3, Microsoft.AspNetCore.Mvc.Testing | Unit и интеграционни тестове |
| GitHub Actions | Компилация, тестове и проверка на миграциите при всяка промяна |

## Стартиране

### Необходимо

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- SQL Server LocalDB (идва с Visual Studio) или друг SQL Server 2019+.
  Без SQL Server приложението може да работи и със SQLite (виж по-долу).

### С SQL Server LocalDB (по подразбиране)

```bash
git clone https://github.com/Hristza/Dancing-Web-App-Graduation-Project.git
```

```bash
cd Dancing-Web-App-Graduation-Project
```

```bash
dotnet run --project src/DancingWebApp
```

Приложението се отваря на http://localhost:5077. При първото стартиране базата данни се
създава автоматично (прилагат се миграциите), а в режим на разработка се зареждат
демонстрационни школи, курсове и тестови профили.

### Със SQLite (без инсталиран SQL Server)

Linux / macOS:

```bash
Database__Provider=Sqlite dotnet run --project src/DancingWebApp
```

Windows PowerShell:

```powershell
$env:Database__Provider="Sqlite"; dotnet run --project src/DancingWebApp
```

Базата се създава във файла `src/DancingWebApp/App_Data/dancehub.db` (не се качва в GitHub).

### Тестове

```bash
dotnet test --solution DancingWebApp.slnx
```

## Необходими настройки

Настройките са в `src/DancingWebApp/appsettings.json`. Тайни стойности **не се записват** в
хранилището – задават се с [user-secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets)
или с променливи на средата.

| Настройка | Описание | По подразбиране |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | Връзка към SQL Server | LocalDB, база `DancingWebApp` |
| `Database:Provider` | `SqlServer` или `Sqlite` | `SqlServer` |
| `ConnectionStrings:Sqlite` | Файл на SQLite базата | `App_Data/dancehub.db` |
| `Seed:DemoData` | Демонстрационни данни при празна база | `true` само в Development |
| `Seed:AdminEmail`, `Seed:AdminPassword` | Първи администратор (за реална среда) | празно |
| `Security:AuthRequestsPerMinute` | Ограничение на опитите за вход и регистрация от един адрес | `10` |

Пример за администратор в реална среда (паролата остава само на вашия компютър):

```bash
dotnet user-secrets set "Seed:AdminEmail" "admin@your-school.bg" --project src/DancingWebApp
```

```bash
dotnet user-secrets set "Seed:AdminPassword" "<силна парола>" --project src/DancingWebApp
```

## Тестови потребители и роли

Създават се само в режим на разработка (`Seed:DemoData = true`). Адресите са от домейна
`example.com`, а паролите са само за демонстрация.

| Имейл | Парола | Роля |
|---|---|---|
| admin@example.com | `Admin123!` | Администратор |
| maria.petrova@example.com | `Manager123!` | Управител на школа (Латино Ритъм, Студио „Арабеск“) |
| georgi.ivanov@example.com | `Manager123!` | Управител на школа (3 школи) |
| ivan.stoyanov@example.com | `Student123!` | Курсист |
| elena.dimitrova@example.com | `Student123!` | Курсист |
| nikolay.kolev@example.com | `Student123!` | Курсист |

| Роля | Права |
|---|---|
| Посетител | Разглежда и търси школи, курсове и стилове |
| Курсист (`Student`) | Записва се в курсове, отменя заявки, вижда „Моите курсове“ |
| Управител на школа (`SchoolManager`) | Управлява своите школи, инструктори, курсове, график и заявки |
| Администратор (`Administrator`) | Всичко на управителя за всички школи, потребители и роли, танцови стилове |

## Структура на базата данни

![ER диаграма](docs/images/er-diagram.png)

| Таблица | Описание | Ключове и ограничения |
|---|---|---|
| `AspNetUsers` | Потребители (Identity + име, фамилия, дата на регистрация) | PK `Id`, уникален имейл |
| `AspNetRoles`, `AspNetUserRoles` | Роли: Administrator, SchoolManager, Student | – |
| `DanceSchools` | Школи: име, описание, град, адрес, контакти, лого | FK `ManagerId` → AspNetUsers, индекс по град |
| `Instructors` | Инструктори на школа | FK `DanceSchoolId` → DanceSchools |
| `DanceStyles` | Танцови стилове | уникално име |
| `Courses` | Курсове: ниво, месечна такса, места, активност | FK към школа, стил и инструктор; CHECK места 1–200, такса ≥ 0 |
| `CourseSessions` | Седмични занятия: ден, начален и краен час | FK `CourseId`; CHECK край > начало |
| `Enrollments` | Заявки: статус, съобщение, дати | PK (`StudentId`, `CourseId`), индекс (`CourseId`, `Status`) |

Пълният скрипт: [docs/database/schema.sql](docs/database/schema.sql)
(генерира се с `dotnet ef migrations script --idempotent --project src/DancingWebApp`).

## Структура на проекта

```
src/DancingWebApp/
  Controllers/        публични контролери и REST API (Api/)
  Areas/Manage/       управление на школи, курсове, график и заявки
  Areas/Admin/        административен панел
  Services/           бизнес логика (каталог, записване, график, школи)
  Data/               модел, DbContext, миграции, начални данни
  Models/             модели на изгледите и формите
  Infrastructure/     сигурност, локализация, помощни класове
  Views/, wwwroot/    Razor изгледи, CSS, JavaScript
tests/DancingWebApp.Tests/
  Unit/               тестове на услугите
  Integration/        тестове на цялото приложение
docs/                 документация, SQL скрипт, екранни снимки
.github/workflows/    автоматични проверки (CI)
```

## Автор

**Христофор Жорев Георгиев**, ученик от XII „В“ клас, ЧПГ за дигитални науки „Софтуни Будител“, гр. София.
Професия 481030 „Приложен програмист“, специалност 4810301 „Приложно програмиране“.

