using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service.Contracts;
using Service.Shared.DataTransferObjects;
using InnoClinic.Shared.Constants;
using Entities.Shared;

namespace ServicesPresentation.Controllers
{
    [ApiController]
    [Route("api/services")]
    public class ServicesController : ControllerBase
    {
        private readonly IServicesService _servicesService;

        public ServicesController(IServicesService servicesService)
        {
            _servicesService = servicesService;
        }

        [HttpGet("time-segments/{doctorId:guid}")]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Patient}")]
        public async Task<IActionResult> GetBookedSegmentsByDoctorId(Guid doctorId, [FromQuery] DateOnly? date, CancellationToken cancellationToken)
        {
            var segments = await _servicesService.GetDoctorBookedSegmentsAsync(doctorId, date, cancellationToken);
            return Ok(segments);
        }

        [HttpPost("time-segments")]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Patient}")]
        public async Task<IActionResult> BookSegment([FromBody] BookTimeSegmentDto dto, CancellationToken cancellationToken)
        {
            var result = await _servicesService.BookTimeSegmentAsync(dto, cancellationToken);
            if (result.IsFailure)
                return MapError(result.Error);

            return StatusCode(StatusCodes.Status201Created, result.Value);
        }

        [HttpGet("doctor-profiles")]
        [Authorize]
        public async Task<IActionResult> GetDoctorProfiles(CancellationToken cancellationToken)
        {
            var profiles = await _servicesService.GetAllDoctorProfilesAsync(cancellationToken);
            return Ok(profiles);
        }

        [HttpPost("doctor-profiles")]
        //[Authorize(Roles = $"{AppRoles.Admin}")]
        public async Task<IActionResult> CreateDoctorProfile([FromBody] CreateDoctorProfileDto profileDto, CancellationToken cancellationToken)
        {
            var result = await _servicesService.CreateDoctorProfileAsync(profileDto, cancellationToken);
            if (result.IsFailure)
                return MapError(result.Error);

            return Created();
        }

        [HttpDelete("doctor-profiles/{id:guid}")]
        [Authorize(Roles = $"{AppRoles.Admin}")]
        public async Task<IActionResult> DeleteDoctorAsync(Guid id, CancellationToken cancellationToken)
        {
            var result = await _servicesService.DeleteDoctorAsync(id, cancellationToken);
            if (result.IsFailure)
                return MapError(result.Error);

            return NoContent();
        }

        [Authorize(Roles = $"{AppRoles.Patient},{AppRoles.Admin}")]
        [HttpDelete("time-segments/{id:guid}")]
        public async Task<IActionResult> DeleteTimeSegment(Guid id, CancellationToken cancellationToken)
        {
            var result = await _servicesService.DeleteTimeSegmentAsync(id, User, cancellationToken);
            if (result.IsFailure)
                return MapError(result.Error);

            return NoContent();
        }

        private IActionResult MapError(Error error) => error.Code switch
        {
            "BadRequest" or "Validation" => BadRequest(new { message = error.Message }),
            "Conflict" => Conflict(new { message = error.Message }),
            "NotFound" => NotFound(new { message = error.Message }),
            "Forbidden" => StatusCode(StatusCodes.Status403Forbidden, new { message = error.Message }),
            _ => BadRequest(new { message = error.Message })
        };
    }
}
