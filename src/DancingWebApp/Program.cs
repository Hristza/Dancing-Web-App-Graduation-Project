using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using System.Threading.RateLimiting;
using DancingWebApp.Data;
using DancingWebApp.Data.Entities;
using DancingWebApp.Data.Seeding;
using DancingWebApp.Infrastructure;
using DancingWebApp.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.WebEncoders;

var builder = WebApplication.CreateBuilder(args);

// ---------- База данни ----------
// По подразбиране се използва Microsoft SQL Server. SQLite е за автоматичните тестове
// и за демонстрация на компютър без SQL Server (настройка Database:Provider = Sqlite).
var databaseProvider = builder.Configuration["Database:Provider"] ?? "SqlServer";
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (databaseProvider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
    {
        var sqlite = builder.Configuration.GetConnectionString("Sqlite")
            ?? throw new InvalidOperationException("Липсва низ за връзка 'Sqlite'.");
        options.UseSqlite(sqlite).AddInterceptors(new SqliteUnicodeInterceptor());
    }
    else
    {
        var sqlServer = builder.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Липсва низ за връзка 'DefaultConnection'.");
        options.UseSqlServer(sqlServer);
    }
});
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// ---------- Потребители и роли (ASP.NET Core Identity) ----------
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
        // Същата дължина на ключовете като в първата миграция (InitialCreate).
        options.Stores.MaxLengthForKeys = 128;

        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;

        // След 5 грешни опита профилът се заключва за 10 минути (защита от отгатване на парола).
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<BulgarianIdentityErrorDescriber>()
    .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>();

// Промените в ролите и блокирането от администратор влизат в сила до 1 минута,
// без потребителят да трябва да излезе и да влезе отново.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "DanceHub.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;

    // REST интерфейсът връща 401/403 вместо пренасочване към страницата за вход.
    options.Events.OnRedirectToLogin = context => RedirectOrStatus(context, StatusCodes.Status401Unauthorized);
    options.Events.OnRedirectToAccessDenied = context => RedirectOrStatus(context, StatusCodes.Status403Forbidden);
});

// ---------- Бизнес логика ----------
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();
builder.Services.AddScoped<IScheduleService, ScheduleService>();
builder.Services.AddScoped<ISchoolService, SchoolService>();

// ---------- MVC, валидация и защита ----------
builder.Services.AddControllersWithViews(options =>
{
    // Всяка POST заявка от форма трябва да съдържа антифалшификационен токен (защита от CSRF).
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.ModelBinderProviders.Insert(0, new FlexibleDecimalModelBinderProvider());

    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => "Полето е задължително.");
    messages.SetMissingBindRequiredValueAccessor(name => $"Липсва стойност за „{name}“.");
    messages.SetMissingKeyOrValueAccessor(() => "Полето е задължително.");
    messages.SetMissingRequestBodyRequiredValueAccessor(() => "Липсва тяло на заявката.");
    messages.SetAttemptedValueIsInvalidAccessor((value, _) => $"Стойността „{value}“ е невалидна.");
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Стойността „{value}“ е невалидна.");
    messages.SetUnknownValueIsInvalidAccessor(_ => "Въведената стойност е невалидна.");
    messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Въведената стойност е невалидна.");
    messages.SetValueIsInvalidAccessor(value => $"Стойността „{value}“ е невалидна.");
    messages.SetValueMustBeANumberAccessor(_ => "Полето трябва да е число.");
    messages.SetNonPropertyValueMustBeANumberAccessor(() => "Полето трябва да е число.");
})
// В REST интерфейса изброимите типове (ниво, статус, ден) се връщат като текст, напр. "Beginner",
// а кирилицата – като четим текст вместо \u041A.
.AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Cyrillic,
        UnicodeRanges.GeneralPunctuation, UnicodeRanges.CurrencySymbols);
});
// Кирилицата в страниците се извежда както е, вместо като кодове от вида &#x41A;.
// Специалните HTML символи (<, >, &, ") продължават да се кодират (защита от XSS).
builder.Services.Configure<WebEncoderOptions>(options =>
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.BasicLatin, UnicodeRanges.Latin1Supplement,
        UnicodeRanges.Cyrillic, UnicodeRanges.GeneralPunctuation, UnicodeRanges.CurrencySymbols));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "DanceHub REST API";
        document.Info.Description = "Публичен REST интерфейс на DanceHub: школи, танцови стилове и курсове.";
        return Task.CompletedTask;
    });
});

// Ограничава опитите за вход и регистрация от един IP адрес.
var authRequestsPerMinute = builder.Configuration.GetValue("Security:AuthRequestsPerMinute", 10);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = authRequestsPerMinute,
            Window = TimeSpan.FromMinutes(1)
        }));
});

var app = builder.Build();

// ---------- Създаване на базата и начални данни ----------
await DbInitializer.InitializeAsync(app.Services, app.Configuration, app.Logger);

// ---------- Обработка на заявките ----------
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseSecurityHeaders(app.Environment.IsDevelopment());

// Страници за грешки 404/403 за потребителите; REST интерфейсът връща JSON (ProblemDetails).
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api"),
    branch => branch.UseStatusCodePagesWithReExecute("/Home/HttpStatus", "?code={0}"));

app.UseHttpsRedirection();

// Интерфейсът е на български: дати, числа и цени се показват по българските правила.
var bulgarian = new CultureInfo("bg-BG");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(bulgarian),
    SupportedCultures = [bulgarian],
    SupportedUICultures = [bulgarian],
    RequestCultureProviders = []
});

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapOpenApi();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

static Task RedirectOrStatus(Microsoft.AspNetCore.Authentication.RedirectContext<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions> context, int statusCode)
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.StatusCode = statusCode;
    }
    else
    {
        context.Response.Redirect(context.RedirectUri);
    }
    return Task.CompletedTask;
}

// Нужно за автоматичните интеграционни тестове (WebApplicationFactory<Program>).
public partial class Program;
