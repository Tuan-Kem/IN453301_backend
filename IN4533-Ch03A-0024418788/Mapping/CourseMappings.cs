using EduHub.Api.Data;
using EduHub.Api.Domain;
using EduHub.Api.Dtos;

namespace EduHub.Api.Mapping;

/// <summary>Entity and DTO conversions for courses (manual mapping, see section 3.9).</summary>
public static class CourseMappings
{
    // TODO(ch3a-T2): build a Course from the request (trim the title).
    public static Course ToEntity(this CreateCourseRequest r) =>
        new() { Title = r.Title.Trim(), Capacity = r.Capacity, Fee = r.Fee };

    // TODO(ch3a-T2): copy the request fields onto an existing tracked entity (trim the title).
    public static void ApplyTo(this UpdateCourseRequest r, Course entity)
    {
        entity.Title = r.Title.Trim();
        entity.Capacity = r.Capacity;
        entity.Fee = r.Fee;
    }
    // TODO(ch3a-T2): Course -> CourseDto.
    public static CourseDto ToDto(this Course c) => new(c.Id, c.Title, c.Capacity, c.Fee);

    // TODO(ch3a-T2): CourseSummary -> CourseDetailDto.
    public static CourseDetailDto ToDto(this CourseSummary s) =>
        new(s.Id, s.Title, s.Capacity, s.Fee, s.RegisteredCount);
}
