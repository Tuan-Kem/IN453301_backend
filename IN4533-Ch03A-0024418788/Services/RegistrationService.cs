using EduHub.Api.Data;
using EduHub.Api.Domain;
using EduHub.Api.Dtos;
using EduHub.Api.Mapping;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EduHub.Api.Services;

public class RegistrationService : IRegistrationService
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;

    public RegistrationService(AppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    // TODO(ch3a-T6): NotFound when the course is missing. Otherwise AsNoTracking + Where(courseId and optional status)
    //   + OrderBy Id + Select straight to RegistrationDto (member name through r.Member.FullName: a JOIN, not Include).
    
    public async Task<ServiceResult<IReadOnlyList<RegistrationDto>>> GetByCourseAsync(
        int courseId, RegistrationStatus? status)
    {
        if (!await _db.Courses.AnyAsync(c => c.Id == courseId))
            return ServiceResult<IReadOnlyList<RegistrationDto>>.NotFound($"Course {courseId} does not exist.");

        // Select only the columns of the DTO (member name comes from a JOIN), nothing is tracked.
        IReadOnlyList<RegistrationDto> list = await _db.Registrations
            .AsNoTracking()
            .Where(r => r.CourseId == courseId && (status == null || r.Status == status))
            .OrderBy(r => r.Id)
            .Select(r => new RegistrationDto(r.Id, r.MemberId, r.Member.FullName, r.CourseId, r.Status, r.RegisteredAt))
            .ToListAsync();
        return ServiceResult<IReadOnlyList<RegistrationDto>>.Ok(list);
    }

    // TODO(ch3a-T5): load the course with Include(c => c.Registrations); NotFound for a missing course or member;
    //   Conflict when the member already has a registration for the course;
    //   Conflict when the number of non-cancelled registrations >= Capacity;
    //   otherwise add Registration(Status = Pending, RegisteredAt = _clock.UtcNow) and SaveChangesAsync.
    //   Catch DbUpdateException whose InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
    //   and return Conflict (two concurrent requests can both pass the check).
    public async Task<ServiceResult<RegistrationDto>> RegisterAsync(int courseId, int memberId)
    {
        // Include: we need the registrations to check duplicates and remaining seats.
        var course = await _db.Courses
            .Include(c => c.Registrations)
            .FirstOrDefaultAsync(c => c.Id == courseId);
        if (course is null)
            return ServiceResult<RegistrationDto>.NotFound($"Course {courseId} does not exist.");

        var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == memberId);
        if (member is null)
            return ServiceResult<RegistrationDto>.NotFound($"Member {memberId} does not exist.");

        if (course.Registrations.Any(r => r.MemberId == memberId))
            return ServiceResult<RegistrationDto>.Conflict(
                $"Member {memberId} has already registered for course {courseId}.");

        var active = course.Registrations.Count(r => r.Status != RegistrationStatus.Cancelled);
        if (active >= course.Capacity)
            return ServiceResult<RegistrationDto>.Conflict($"Course {courseId} is full ({course.Capacity} seats).");

        var registration = new Registration
        {
            Member = member,
            CourseId = courseId,
            Status = RegistrationStatus.Pending,
            RegisteredAt = _clock.UtcNow,
        };
        _db.Registrations.Add(registration);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Two concurrent requests passed the check above; the unique index has the last word.
            return ServiceResult<RegistrationDto>.Conflict(
                $"Member {memberId} has already registered for course {courseId}.");
        }
        return ServiceResult<RegistrationDto>.Ok(registration.ToDto());
    }
    // TODO(ch3a-T5): NotFound when missing (Include the member). Allowed changes: pending -> confirmed,
    //   pending -> cancelled, confirmed -> cancelled; anything else is a Conflict. Then save and return the DTO.
    public async Task<ServiceResult<RegistrationDto>> ChangeStatusAsync(int id, RegistrationStatus newStatus)
    {
        var registration = await _db.Registrations
            .Include(r => r.Member)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (registration is null)
            return ServiceResult<RegistrationDto>.NotFound($"Registration {id} does not exist.");

        // Allowed: pending -> confirmed, pending -> cancelled, confirmed -> cancelled.
        var allowed = (registration.Status, newStatus) is
            (RegistrationStatus.Pending, RegistrationStatus.Confirmed) or
            (RegistrationStatus.Pending, RegistrationStatus.Cancelled) or
            (RegistrationStatus.Confirmed, RegistrationStatus.Cancelled);
        if (!allowed)
            return ServiceResult<RegistrationDto>.Conflict(
                $"Cannot change a {registration.Status.ToString().ToLowerInvariant()} registration to {newStatus.ToString().ToLowerInvariant()}.");

        registration.Status = newStatus;
        await _db.SaveChangesAsync();
        return ServiceResult<RegistrationDto>.Ok(registration.ToDto());
    }
}
