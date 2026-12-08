using AppointmentPresentation.Extensions;
using AppointmentPresentation.Options;
using DotNetEnv;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.Extensions.Options;
using Service.Contracts;
using Service.Handlers;
using Service.Mapping;
using Service.Validators;
using AppointmentPresentation.Middleware;

if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("APPOINTMENT_DB_CONNECTION")))
{
    Env.Load();
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureSqlContext();

builder.Services.ConfigureJwt();

builder.Services
    .AddOptions<ServiceUrlsOptions>()
    .Bind(builder.Configuration.GetSection(ServiceUrlsOptions.SectionName))
    .Validate(o => Uri.TryCreate(o.ServicesServiceUrl, UriKind.Absolute, out _), "ServicesServiceUrl must be a valid URI.")
    .ValidateOnStart();

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<ForwardAuthorizationHandler>();

builder.Services
    .AddHttpClient<IServicesTimeSegmentClient, ServicesTimeSegmentClient>((sp, client) =>
    {
        var urls = sp.GetRequiredService<IOptions<ServiceUrlsOptions>>().Value;
        client.BaseAddress = new Uri(urls.ServicesServiceUrl);
    })
    .AddHttpMessageHandler<ForwardAuthorizationHandler>();

builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddMaps(typeof(MappingProfile).Assembly);
});

builder.Services.ConfigureRepository();
builder.Services.ConfigureService();

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssembly(typeof(AppointmentForCreationDtoValidator).Assembly);

var app = builder.Build();

app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
