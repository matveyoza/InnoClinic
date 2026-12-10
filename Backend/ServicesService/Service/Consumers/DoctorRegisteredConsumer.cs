using MassTransit;
using Microsoft.Extensions.Logging;
using Service.Contracts;
using InnoClinic.Shared.Events;
using InnoClinic.Shared.Constants;
using Service.Shared.DataTransferObjects;

namespace Service.Consumers
{
    public sealed class DoctorRegisteredConsumer(IServicesService servicesService, ILogger<DoctorRegisteredConsumer> logger) : IConsumer<UserRegisteredEvent>
    {
        public async Task Consume(ConsumeContext<UserRegisteredEvent> context)
        {
            var msg = context.Message;

            if (!string.Equals(msg.Role, AppRoles.Doctor, StringComparison.OrdinalIgnoreCase))
                return;


            var dto = new CreateDoctorProfileDto
            {
                UserId = Guid.Parse(msg.UserId),
                FirstName = msg.FirstName!,
                LastName = msg.LastName!,
                Specialty = msg.Specialty!,
                RoomNumber = msg.RoomNumber!.Value,
                AppointmentDuration = msg.AppointmentDuration!.Value
            };

            var result = await servicesService.CreateDoctorProfileAsync(dto, context.CancellationToken);
            if (!result.IsSuccess)
                throw new InvalidOperationException($"Failed to create doctor profile for {msg.UserId}: {result.ErrorMessage}");

            logger.LogInformation("Created doctor profile for {UserId} via RabbitMQ.", msg.UserId);
        }
    }
}
