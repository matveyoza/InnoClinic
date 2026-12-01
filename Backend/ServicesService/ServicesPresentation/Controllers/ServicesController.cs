using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service.Contracts;
using Service.Shared.DataTransferObjects;
using InnoClinic.Shared.Constants;
using Repository.Migrations;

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
            var created = await _servicesService.BookTimeSegmentAsync(dto, cancellationToken);

            if(!created)
                return BadRequest(new { message = "Time segment booking failed." });

            return Created();
        }

        [HttpGet("doctor-profiles")]
        [Authorize]
        public async Task<IActionResult> GetDoctorProfiles(CancellationToken cancellationToken)
        {
            var profiles = await _servicesService.GetAllDoctorProfilesAsync(cancellationToken);
            return Ok(profiles);
        }

        [HttpPost("doctor-profiles")]
        [Authorize(Roles = $"{AppRoles.Admin}")]
        public async Task<IActionResult> CreateDoctorProfile([FromBody] CreateDoctorProfileDto profileDto, CancellationToken cancellationToken)
        {
            var created = await _servicesService.CreateDoctorProfileAsync(profileDto, cancellationToken);
            if (!created)
                return BadRequest(new { message = "Doctor profile creation failed." });

            return Created();
        }

        [HttpDelete("doctor-profiles/{id:guid}")]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Patient}")]
        public async Task<IActionResult> DeleteDoctorAsync(Guid id, CancellationToken cancellationToken)
        {
            var result = await _servicesService.DeleteDoctorAsync(id, cancellationToken);

            if (!result)
                return BadRequest(new { error = "Something went wrong during doctor deletion." });

            return NoContent();
        }
    }
}
