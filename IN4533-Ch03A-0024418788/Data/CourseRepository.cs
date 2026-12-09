using EduHub.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Api.Data;

public class CourseRepository : ICourseRepository
{
    private readonly AppDbContext _db;
    public CourseRepository(AppDbContext db) => _db = db;

    // TODO(ch3a-T4): tracked entity by id (FirstOrDefaultAsync); null when not found.
    public Task<Course?> GetByIdAsync(int id)
        => _db.Courses.FirstOrDefaultAsync(c => c.Id == id);


    // TODO(ch3a-T4): read model for one course: AsNoTracking + Where + Select to CourseSummary,
    //   RegisteredCount = number of registrations whose Status != Cancelled.
    public Task<CourseSummary?> GetSummaryAsync(int id)
    => _db.Courses
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CourseSummary(c.Id, c.Title, c.Capacity, c.Fee,
                c.Registrations.Count(r => r.Status != RegistrationStatus.Cancelled)))
            .FirstOrDefaultAsync();

    // TODO(ch3a-T6): AsNoTracking; when search is not blank filter with EF.Functions.ILike(c.Title, $"%{search}%");
    //   OrderBy title, Skip/Take for the page, Select to CourseSummary with the active registration count
    //   as a subquery. The whole list must be ONE SQL statement (no query inside a loop).
    public async Task<IReadOnlyList<CourseSummary>> SearchAsync(string? search, int page, int size)
    {
        var query = _db.Courses.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(c => EF.Functions.ILike(c.Title, pattern));
        }

        // One SQL statement: the registration count is a correlated subquery, not a query per course (no N+1).
        return await query
            .OrderBy(c => c.Title)
            .Skip((page - 1) * size).Take(size)
            .Select(c => new CourseSummary(c.Id, c.Title, c.Capacity, c.Fee,
                c.Registrations.Count(r => r.Status != RegistrationStatus.Cancelled)))
            .ToListAsync();
    }
    // TODO(ch3a-T4): AnyAsync on the title, ignoring the course with id == exceptId when it is given.
    public Task<bool> TitleExistsAsync(string title, int? exceptId = null)
        => _db.Courses.AnyAsync(c => c.Title == title && (exceptId == null || c.Id != exceptId));

    // TODO(ch3a-T4): AnyAsync on registrations of this course.
    public Task<bool> HasRegistrationsAsync(int id)
        => _db.Registrations.AnyAsync(r => r.CourseId == id);

    // TODO(ch3a-T4): mark as Added / Removed; SaveChangesAsync actually writes.
    public void Add(Course course) => _db.Courses.Add(course);
    public void Remove(Course course) => _db.Courses.Remove(course);
    public Task<int> SaveChangesAsync() => _db.SaveChangesAsync();
}
