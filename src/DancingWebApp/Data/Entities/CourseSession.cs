namespace DancingWebApp.Data.Entities;

// Едно повтарящо се занятие в седмичния график на курс (напр. вторник 19:00-20:30).
public class CourseSession
{
    public int Id { get; set; }

    public DayOfWeek DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
}
