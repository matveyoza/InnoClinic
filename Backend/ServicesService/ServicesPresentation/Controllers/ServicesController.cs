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

        [HttpGet("doctor-profiles")]
        [Authorize]
        public async Task<IActionResult> GetDoctorProfiles(CancellationToken cancellationToken)
        {
            var profiles = await _servicesService.GetAllDoctorProfilesAsync(cancellationToken);
            if (!profiles.IsSuccess)
                return StatusCode(profiles.StatusCode, profiles.ErrorMessage);

            return StatusCode(profiles.StatusCode, profiles.Value);
        }
    }
}