using AppointmentPresentation.Extensions;
using AppointmentPresentation.Grpc;
using AppointmentPresentation.Middleware;
using AppointmentPresentation.Options;
using DotNetEnv;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Options;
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
builder.Services.AddGrpc();

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssembly(typeof(AppointmentForCreationDtoValidator).Assembly);

var app = builder.Build();

app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

app.UseHttpsRedirection();

app.UseCors(AppConstants.CorsPolicy);

app.UseGrpcWeb();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGrpcService<AppointmentsGrpcService>().EnableGrpcWeb().RequireCors(AppConstants.CorsPolicy);

app.Run();