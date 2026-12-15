using AppointmentPresentation.Extensions;
using AppointmentPresentation.Middleware;
using AppointmentPresentation.Options;
using DotNetEnv;
using FluentValidation;
using FluentValidation.AspNetCore;
using InnoClinic.Grpc.TimeSegments;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Options;
using Service.Clients;
using Service.Constants;
using Service.Contracts;
using Service.Handlers;
using Service.Mapping;
using Service.Validators;

if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("APPOINTMENT_DB_CONNECTION")))
{
    Env.Load();
}

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ConfigureEndpointDefaults(listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http1AndHttp2;
    });
});

builder.Services.ConfigureSqlContext();

builder.Services.ConfigureJwt();

builder.Services.ConfigureCors(builder.Configuration);

builder.Services
    .AddOptions<ServiceUrlsOptions>()
    .Bind(builder.Configuration.GetSection(ServiceUrlsOptions.SectionName))
    .Validate(o => Uri.TryCreate(o.ServicesServiceUrl, UriKind.Absolute, out _), "ServicesServiceUrl must be a valid URI.")
    .ValidateOnStart();

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<ForwardAuthorizationHandler>();

builder.Services
    .AddGrpcClient<TimeSegmentsGrpc.TimeSegmentsGrpcClient>((sp, options) =>
    {
        var urls = sp.GetRequiredService<IOptions<ServiceUrlsOptions>>().Value;
        options.Address = new Uri(urls.ServicesServiceUrl);
    })
    .AddHttpMessageHandler<ForwardAuthorizationHandler>()
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        EnableMultipleHttp2Connections = true
    });

builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddMaps(typeof(MappingProfile).Assembly);
});

builder.Services.ConfigureRepository();
builder.Services.ConfigureService();

builder.Services.AddScoped<IServicesTimeSegmentClient, ServicesTimeSegmentClient>();

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssembly(typeof(AppointmentForCreationDtoValidator).Assembly);

var app = builder.Build();

app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

app.UseHttpsRedirection();

app.UseCors(AppConstants.CorsPolicy);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();