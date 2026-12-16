using DancingWebApp.Data;
using DancingWebApp.Data.Entities;
using DancingWebApp.Data.Enums;
using DancingWebApp.Infrastructure;
using DancingWebApp.Models.Catalog;
using Microsoft.EntityFrameworkCore;

namespace DancingWebApp.Services;

// Четене на данни за публичния каталог: школи, курсове, стилове и статистика.
// Използва се и от MVC контролерите, и от REST интерфейса, за да няма повторение на логика.
public interface ICatalogService
{
    Task<HomeStats> GetStatsAsync();
    Task<IReadOnlyList<string>> GetCitiesAsync();
    Task<IReadOnlyList<StyleItem>> GetStylesAsync();
    Task<PagedResult<CourseListItem>> SearchCoursesAsync(CourseFilter filter);
    Task<CourseDetails?> GetCourseAsync(int id, bool includeInactive = false);
    Task<IReadOnlyList<SchoolListItem>> SearchSchoolsAsync(string? search, string? city);
    Task<SchoolDetails?> GetSchoolAsync(int id);
}

public class CatalogService(ApplicationDbContext db) : ICatalogService
{
    public const int MaxPageSize = 50;

    public async Task<HomeStats> GetStatsAsync() => new()
    {
        SchoolCount = await db.DanceSchools.CountAsync(),
        CourseCount = await db.Courses.CountAsync(c => c.IsActive),
        InstructorCount = await db.Instructors.CountAsync(),
        CityCount = await db.DanceSchools.Select(s => s.City).Distinct().CountAsync()
    };

    public async Task<IReadOnlyList<string>> GetCitiesAsync() =>
        await db.DanceSchools.AsNoTracking()
            .Select(s => s.City)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();

    public async Task<IReadOnlyList<StyleItem>> GetStylesAsync() =>
        await db.DanceStyles.AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new StyleItem
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                CourseCount = s.Courses.Count(c => c.IsActive)
            })
            .ToListAsync();

    public async Task<PagedResult<CourseListItem>> SearchCoursesAsync(CourseFilter filter)
    {
        var pageSize = Math.Clamp(filter.PageSize, 1, MaxPageSize);
        var query = db.Courses.AsNoTracking().Where(c => c.IsActive);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            // Търсенето не различава малки и главни букви („салса“ намира „Салса“).
            var text = filter.Search.Trim().ToLower();
            query = query.Where(c =>
                c.Title.ToLower().Contains(text) ||
                c.Description.ToLower().Contains(text) ||
                c.DanceSchool.Name.ToLower().Contains(text) ||
                c.DanceStyle.Name.ToLower().Contains(text) ||
                (c.Instructor.FirstName + " " + c.Instructor.LastName).ToLower().Contains(text));
        }
        if (!string.IsNullOrWhiteSpace(filter.City))
        {
            var city = filter.City.Trim();
            query = query.Where(c => c.DanceSchool.City == city);
        }
        if (filter.StyleId.HasValue)
        {
            query = query.Where(c => c.DanceStyleId == filter.StyleId.Value);
        }
        if (filter.Level.HasValue)
        {
            // Курс „за всички нива“ е подходящ за всяко търсено ниво.
            var level = filter.Level.Value;
            query = query.Where(c => c.Level == level || c.Level == SkillLevel.AllLevels);
        }
        if (filter.MaxPrice.HasValue)
        {
            var maxPrice = filter.MaxPrice.Value;
            query = query.Where(c => c.MonthlyPrice <= maxPrice);
        }
        if (filter.SchoolId.HasValue)
        {
            query = query.Where(c => c.DanceSchoolId == filter.SchoolId.Value);
        }
        if (filter.Day.HasValue)
        {
            var day = filter.Day.Value;
            query = query.Where(c => c.Sessions.Any(s => s.DayOfWeek == day));
        }
        if (filter.OnlyAvailable)
        {
            query = query.Where(c => c.Enrollments.Count(e => e.Status == EnrollmentStatus.Approved) < c.Capacity);
        }

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        var page = Math.Clamp(filter.Page, 1, totalPages);

        query = filter.Sort switch
        {
            CourseSort.PriceAscending => query.OrderBy(c => c.MonthlyPrice).ThenBy(c => c.Title),
            CourseSort.PriceDescending => query.OrderByDescending(c => c.MonthlyPrice).ThenBy(c => c.Title),
            CourseSort.Newest => query.OrderByDescending(c => c.CreatedOn).ThenByDescending(c => c.Id),
            _ => query.OrderBy(c => c.Title).ThenBy(c => c.Id)
        };

        var items = await ProjectToListItems(query.Skip((page - 1) * pageSize).Take(pageSize)).ToListAsync();

        return new PagedResult<CourseListItem>
        {
            Items = items.Select(SortSessions).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<CourseDetails?> GetCourseAsync(int id, bool includeInactive = false)
    {
        var course = await db.Courses.AsNoTracking()
            .Where(c => c.Id == id && (includeInactive || c.IsActive))
            .Select(c => new CourseDetails
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                Level = c.Level,
                MonthlyPrice = c.MonthlyPrice,
                Capacity = c.Capacity,
                IsActive = c.IsActive,
                ApprovedCount = c.Enrollments.Count(e => e.Status == EnrollmentStatus.Approved),
                PendingCount = c.Enrollments.Count(e => e.Status == EnrollmentStatus.Pending),
                SchoolId = c.DanceSchoolId,
                SchoolName = c.DanceSchool.Name,
                City = c.DanceSchool.City,
                SchoolAddress = c.DanceSchool.Address,
                SchoolPhone = c.DanceSchool.Phone,
                SchoolEmail = c.DanceSchool.Email,
                SchoolLogoUrl = c.DanceSchool.LogoUrl,
                StyleId = c.DanceStyleId,
                StyleName = c.DanceStyle.Name,
                StyleDescription = c.DanceStyle.Description,
                InstructorId = c.InstructorId,
                InstructorName = c.Instructor.FirstName + " " + c.Instructor.LastName,
                InstructorBio = c.Instructor.Bio,
                InstructorPhotoUrl = c.Instructor.PhotoUrl,
                Sessions = c.Sessions
                    .Select(s => new SessionItem(s.DayOfWeek, s.StartTime, s.EndTime))
                    .ToList()
            })
            .FirstOrDefaultAsync();

        return course is null ? null : SortSessions(course);
    }

    public async Task<IReadOnlyList<SchoolListItem>> SearchSchoolsAsync(string? search, string? city)
    {
        var query = db.DanceSchools.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim().ToLower();
            query = query.Where(s => s.Name.ToLower().Contains(text) || s.Description.ToLower().Contains(text));
        }
        if (!string.IsNullOrWhiteSpace(city))
        {
            var cityName = city.Trim();
            query = query.Where(s => s.City == cityName);
        }

        var schools = await query
            .OrderBy(s => s.Name)
            .Select(s => new SchoolListItem
            {
                Id = s.Id,
                Name = s.Name,
                City = s.City,
                Address = s.Address,
                Description = s.Description,
                LogoUrl = s.LogoUrl,
                CourseCount = s.Courses.Count(c => c.IsActive),
                InstructorCount = s.Instructors.Count
            })
            .ToListAsync();

        var styles = await GetStyleNamesBySchoolAsync(schools.Select(s => s.Id).ToList());
        foreach (var school in schools)
        {
            school.Styles = styles.GetValueOrDefault(school.Id, []);
        }
        return schools;
    }

    public async Task<SchoolDetails?> GetSchoolAsync(int id)
    {
        var school = await db.DanceSchools.AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new SchoolDetails
            {
                Id = s.Id,
                Name = s.Name,
                City = s.City,
                Address = s.Address,
                Description = s.Description,
                LogoUrl = s.LogoUrl,
                Phone = s.Phone,
                Email = s.Email,
                CreatedOn = s.CreatedOn,
                ManagerName = s.Manager.FirstName + " " + s.Manager.LastName,
                CourseCount = s.Courses.Count(c => c.IsActive),
                InstructorCount = s.Instructors.Count,
                Instructors = s.Instructors
                    .OrderBy(i => i.FirstName).ThenBy(i => i.LastName)
                    .Select(i => new InstructorItem
                    {
                        Id = i.Id,
                        FullName = i.FirstName + " " + i.LastName,
                        Bio = i.Bio,
                        PhotoUrl = i.PhotoUrl,
                        CourseCount = i.Courses.Count(c => c.IsActive)
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (school is null)
        {
            return null;
        }

        var courses = await ProjectToListItems(db.Courses.AsNoTracking()
                .Where(c => c.DanceSchoolId == id && c.IsActive)
                .OrderBy(c => c.Title))
            .ToListAsync();

        school.Courses = courses.Select(SortSessions).ToList();
        school.Styles = courses.Select(c => c.StyleName).Distinct().OrderBy(n => n, StringComparer.CurrentCulture).ToList();
        return school;
    }

    // Стиловете на активните курсове за всяка школа. Изчислява се с отделна заявка,
    // защото DISTINCT във вложена колекция не се поддържа от SQLite (няма APPLY).
    private async Task<Dictionary<int, IReadOnlyList<string>>> GetStyleNamesBySchoolAsync(List<int> schoolIds)
    {
        var pairs = await db.Courses.AsNoTracking()
            .Where(c => c.IsActive && schoolIds.Contains(c.DanceSchoolId))
            .Select(c => new { c.DanceSchoolId, c.DanceStyle.Name })
            .Distinct()
            .ToListAsync();

        return pairs
            .GroupBy(p => p.DanceSchoolId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<string>)g.Select(p => p.Name).OrderBy(n => n, StringComparer.CurrentCulture).ToList());
    }

    private static IQueryable<CourseListItem> ProjectToListItems(IQueryable<Course> query) =>
        query.Select(c => new CourseListItem
        {
            Id = c.Id,
            Title = c.Title,
            Level = c.Level,
            MonthlyPrice = c.MonthlyPrice,
            Capacity = c.Capacity,
            ApprovedCount = c.Enrollments.Count(e => e.Status == EnrollmentStatus.Approved),
            SchoolId = c.DanceSchoolId,
            SchoolName = c.DanceSchool.Name,
            City = c.DanceSchool.City,
            StyleId = c.DanceStyleId,
            StyleName = c.DanceStyle.Name,
            InstructorName = c.Instructor.FirstName + " " + c.Instructor.LastName,
            Sessions = c.Sessions
                .Select(s => new SessionItem(s.DayOfWeek, s.StartTime, s.EndTime))
                .ToList()
        });

    // Занятията се подреждат от понеделник до неделя и по начален час.
    private static T SortSessions<T>(T item) where T : CourseListItem
    {
        item.Sessions = item.Sessions
            .OrderBy(s => Display.DayOrder(s.DayOfWeek))
            .ThenBy(s => s.StartTime)
            .ToList();
        return item;
    }
}
