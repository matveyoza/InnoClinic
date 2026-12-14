using Entities.Contracts;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Repository;
using Repository.Persistense;
using Service;
using Service.Constants;
using Service.Consumers;
using Service.Contracts;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

namespace ServicesPresentation.Extensions
{
    public static class ServiceExtensions
    {
        public static void ConfigureCors(this IServiceCollection services, IConfiguration configuration) =>
            services.AddCors(options =>
            {
                options.AddPolicy(AppConstants.CorsPolicy, builder =>
                    builder.WithOrigins(Environment.GetEnvironmentVariable("ALLOWED_ORIGINS")!)
                    .WithMethods("GET", "POST", "PUT", "DELETE")
                    .WithHeaders("Content-Type", "Authorization", "Accept", "X-Requested-With")
                    .AllowCredentials());
            });
        public static void ConfigureSqlContext(this IServiceCollection services)
        {
            var connectionString = Environment.GetEnvironmentVariable("SERVICES_DB_CONNECTION");
            services.AddDbContext<ServicesDbContext>(opts =>
                opts.UseSqlServer(connectionString));
        }

        public static IServiceCollection ConfigureService(this IServiceCollection services) =>
            services.AddScoped<IServicesRepository, ServicesRepository>();
        public static IServiceCollection ConfigureRepository(this IServiceCollection services) =>
            services.AddScoped<IServicesService, ServicesService>();
        public static void ConfigureJwt(this IServiceCollection services)
        {
            var secretKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY");
            var validIssuer = Environment.GetEnvironmentVariable("JWT_VALID_ISSUER");
            var validAudience = Environment.GetEnvironmentVariable("JWT_VALID_AUDIENCE");

            JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {

                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = validIssuer,
                    ValidAudience = validAudience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey!)),

                    RoleClaimType = "role",
                    NameClaimType = "sub"
                };
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        if (string.IsNullOrEmpty(context.Token) &&
                            context.Request.Cookies.TryGetValue("AuthToken", out var cookieToken) &&
                            !string.IsNullOrWhiteSpace(cookieToken))
                        {
                            context.Token = cookieToken;
                        }
                        return Task.CompletedTask;
                    }
                };
            });
        }

        public static void ConfigureMassTransit(this IServiceCollection services)
        {
            var rabbitHost = Environment.GetEnvironmentVariable("RABBITMQ_HOST");
            var rabbitUser = Environment.GetEnvironmentVariable("RABBITMQ_USER")!;
            var rabbitPass = Environment.GetEnvironmentVariable("RABBITMQ_PASS")!;

            services.AddMassTransit(x =>
            {
                x.AddConsumer<DoctorRegisteredConsumer>();

                x.UsingRabbitMq((context, cfg) =>
                {
                    cfg.Host(rabbitHost, "/", h =>
                    {
                        h.Username(rabbitUser);
                        h.Password(rabbitPass);
                    });

                    cfg.ReceiveEndpoint("services-doctor-registered", e =>
                    {
                        e.UseMessageRetry(r => r.Exponential(
                            retryLimit: 3,
                            minInterval: TimeSpan.FromSeconds(1),
                            maxInterval: TimeSpan.FromSeconds(10),
                            intervalDelta: TimeSpan.FromSeconds(2)));

                        e.ConfigureConsumer<DoctorRegisteredConsumer>(context);
                    });
                });
            });
        }
    }
}
