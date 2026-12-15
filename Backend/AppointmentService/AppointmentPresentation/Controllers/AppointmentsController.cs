using AppointmentPresentation.Extensions;
using InnoClinic.Shared.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service.Contracts;
using Service.Shared.DataTransferObjects;
using Service.Shared.Exceptions;

namespace AppointmentPresentation.Controllers;

[ApiController]
[Route("api/appointments")]
[Authorize]
public class AppointmentsController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentsController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Patient},{AppRoles.Doctor},{AppRoles.Admin}")]
    public async Task<IActionResult> GetAppointments(CancellationToken cancellationToken)
    {
        var appointments = await _appointmentService.GetAppointmentsAsync(User.GetUserId(), User.GetRole(), cancellationToken);

        return Ok(appointments);
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Patient},{AppRoles.Admin}")]
    public async Task<IActionResult> CreateAppointment([FromBody] AppointmentForCreationDto appointmentDto, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _appointmentService.CreateAppointmentAsync(User.GetUserId(), User.GetRole(), User.GetUserName(), appointmentDto, cancellationToken);

            return StatusCode(StatusCodes.Status201Created, created);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{AppRoles.Patient},{AppRoles.Admin}")]
    public async Task<IActionResult> DeleteAppointment(Guid id, CancellationToken cancellationToken)
    {
        await _appointmentService.DeleteAppointmentAsync(id, User.GetUserId(), User.GetRole(), cancellationToken);
        return NoContent();
    }

    [HttpPost("rebook/{id:guid}")]
    [Authorize(Roles = $"{AppRoles.Patient},{AppRoles.Admin}")]
    public async Task<IActionResult> RebookAppointment(Guid id, [FromBody] AppointmentForCreationDto appointmentDto, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _appointmentService.RebookAppointmentAsync(id, User.GetUserId(), User.GetRole(), User.GetUserName(), appointmentDto, cancellationToken);

            return StatusCode(StatusCodes.Status201Created, created);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ForbiddenException)
        {
            return Forbid();
        }
        catch (UnauthorizedException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (BadRequestException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}