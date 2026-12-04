using InnoClinic.Shared.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service.Contracts;
using Service.Shared.DataTransferObjects;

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
            if (!segments.IsSuccess)
                return StatusCode(segments.StatusCode, segments.ErrorMessage);

            return StatusCode(segments.StatusCode, segments.Value);
        }

        [HttpPost("time-segments")]
        [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Patient}")]
        public async Task<IActionResult> BookSegment([FromBody] BookTimeSegmentDto dto, CancellationToken cancellationToken)
        {
            var result = await _servicesService.BookTimeSegmentAsync(dto, cancellationToken);
            if (!result.IsSuccess)
                return StatusCode(result.StatusCode, result.ErrorMessage);

            return StatusCode(result.StatusCode, result.Value);
        }

        [HttpGet("doctor-profiles")]
        [Authorize]
        public async Task<IActionResult> GetDoctorProfiles(CancellationToken cancellationToken)
        {
            var profiles = await _servicesService.GetAllDoctorProfilesAsync(cancellationToken);
            if (!profiles.IsSuccess)
                return StatusCode(profiles.StatusCode, profiles.ErrorMessage);

            return StatusCode(profiles.StatusCode, profiles.Value);
        }

        [HttpPost("doctor-profiles")]
        public async Task<IActionResult> CreateDoctorProfile([FromBody] CreateDoctorProfileDto profileDto, CancellationToken cancellationToken)
        {
            var result = await _servicesService.CreateDoctorProfileAsync(profileDto, cancellationToken);
            if (!result.IsSuccess)
                return StatusCode(result.StatusCode, result.ErrorMessage);

            return StatusCode(result.StatusCode);
        }

        [HttpDelete("doctor-profiles/{id:guid}")]
        [Authorize(Roles = $"{AppRoles.Admin}")]
        public async Task<IActionResult> DeleteDoctorAsync(Guid id, CancellationToken cancellationToken)
        {
            var result = await _servicesService.DeleteDoctorAsync(id, cancellationToken);
            if (!result.IsSuccess)
                return StatusCode(result.StatusCode, result.ErrorMessage);

            return StatusCode(result.StatusCode);
        }

        [Authorize(Roles = $"{AppRoles.Patient},{AppRoles.Admin}")]
        [HttpDelete("time-segments/{id:guid}")]
        public async Task<IActionResult> DeleteTimeSegment(Guid id, CancellationToken cancellationToken)
        {
            var result = await _servicesService.DeleteTimeSegmentAsync(id, User, cancellationToken);
            if (!result.IsSuccess)
                return StatusCode(result.StatusCode, result.ErrorMessage);

            return StatusCode(result.StatusCode);
        }
    }
}