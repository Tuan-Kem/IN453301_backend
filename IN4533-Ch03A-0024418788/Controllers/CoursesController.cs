using System.ComponentModel.DataAnnotations;
using EduHub.Api.Dtos;
using EduHub.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CoursesController : ControllerBase
{
    private readonly ICourseService _courses;
    public CoursesController(ICourseService courses) => _courses = courses;

    // TODO(ch3a-T6): add [Range(1, 10_000)] to page and [Range(1, 100)] to size (bad values give 400), call
    //   _courses.GetAllAsync and return Ok(list). Add [ProducesResponseType] for every status this action can return.
    [HttpGet]
    public Task<ActionResult<IReadOnlyList<CourseDetailDto>>> GetAll(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int size = 10)
        => throw new NotImplementedException("TODO(ch3a-T6)");

    // TODO(ch3a-T4): 200 with the DTO, or a 404 Problem Details when GetAsync returns null
    //   (Problem(title: "Not Found", detail: ..., statusCode: StatusCodes.Status404NotFound)).
    [HttpGet("{id:int}")]
    [ProducesResponseType<CourseDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseDetailDto>> GetById(int id)
    {
        var dto = await _courses.GetAsync(id);
        return dto is null
            ? Problem(title: "Not Found", detail: $"Course {id} does not exist.", statusCode: StatusCodes.Status404NotFound)
            : Ok(dto);
    }
    // TODO(ch3a-T4): 201 with a Location header: this.ToActionResult(result, dto => CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto)).
    [HttpPost]
    [ProducesResponseType<CourseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateCourseRequest request)
    {
        var result = await _courses.CreateAsync(request);   // 400 is automatic when the DTO is invalid
        return this.ToActionResult(result,
            dto => CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto));
    }
    // TODO(ch3a-T4): 200 with the updated course, or 404 / 409 through this.ToActionResult(...).
    [HttpPut("{id:int}")]
    [ProducesResponseType<CourseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, UpdateCourseRequest request)
        => this.ToActionResult(await _courses.UpdateAsync(id, request), dto => Ok(dto));


    // TODO(ch3a-T4): 204 No Content, or 404 / 409 through this.ToActionResult(...).
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
        => this.ToActionResult(await _courses.DeleteAsync(id), _ => NoContent());

}
