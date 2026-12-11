using MassTransit;
using Microsoft.Extensions.Logging;
using Service.Contracts;
using InnoClinic.Shared.Events;
using Service.Shared.DataTransferObjects;

namespace Service.Consumers
{
    public sealed class UserRegisteredConsumer(IUserService userService, ILogger<UserRegisteredConsumer> logger) : IConsumer<UserRegisteredEvent>
    {
        public async Task Consume(ConsumeContext<UserRegisteredEvent> context)
        {
            var msg = context.Message;

            var existingResult = await userService.GetUserByIdAsync(Guid.Parse(msg.UserId), context.CancellationToken);
            if (existingResult.IsSuccess)
            {
                logger.LogInformation("User profile already exists for {UserId}, skipping.", msg.UserId);
                return;
            }

            var dto = new UserProfileDto
            {
                Id = msg.UserId,
                Email = msg.Email,
                FirstName = msg.FirstName,
                LastName = msg.LastName,
                UserName = msg.UserName,
                Role = msg.Role
            };

            var result = await userService.CreateUserProfileAsync(dto);
            if (!result.IsSuccess)
                throw new InvalidOperationException($"Failed to create user profile for {msg.UserId}: {result.ErrorMessage}");

            logger.LogInformation("Created user profile for {UserId} via RabbitMQ.", msg.UserId);
        }
    }
}
