using EduHub.Api.Domain;
using EduHub.Api.Dtos;
using EduHub.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Api.Controllers;

[ApiController]
[Route("api")]
public class RegistrationsController : ControllerBase
{
    private readonly IRegistrationService _registrations;
    public RegistrationsController(IRegistrationService registrations) => _registrations = registrations;

    // TODO(ch3a-T6): this.ToActionResult(await _registrations.GetByCourseAsync(courseId, status), list => Ok(list)).
    [HttpGet("courses/{courseId:int}/registrations")]
    [ProducesResponseType<IReadOnlyList<RegistrationDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCourse(int courseId, [FromQuery] RegistrationStatus? status)
        => this.ToActionResult(await _registrations.GetByCourseAsync(courseId, status), list => Ok(list));

    // TODO(ch3a-T5): 201 Created with Location "/api/registrations/{id}", or 404 / 409 through this.ToActionResult(...).
    [HttpPost("courses/{courseId:int}/registrations")]
    [ProducesResponseType<RegistrationDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
     public async Task<IActionResult> Register(int courseId, CreateRegistrationRequest request)
    {
        var result = await _registrations.RegisterAsync(courseId, request.MemberId);
        return this.ToActionResult(result, dto => Created($"/api/registrations/{dto.Id}", dto));
    }
    // TODO(ch3a-T5): 200 with the updated registration, or 404 / 409. request.Status is never null here
    //   once the DTO validation of T2 is in place (use request.Status!.Value).
    [HttpPatch("registrations/{id:int}")]
    [ProducesResponseType<RegistrationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangeStatus(int id, UpdateRegistrationStatusRequest request)
        => this.ToActionResult(await _registrations.ChangeStatusAsync(id, request.Status!.Value), dto => Ok(dto));
}
