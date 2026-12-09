using AuthPresentation.Extensions;
using AuthPresentation.Options;
using DotNetEnv;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.Extensions.Options;
using Service;
using Service.Constants;
using Service.Contracts;
using Service.Mapping;

var builder = WebApplication.CreateBuilder(args);

if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AUTH_DB_CONNECTION")))
{
    Env.Load();
}

builder.Services.ConfigureSqlContext();

builder.Services.ConfigureIdentity();

builder.Services.ConfigureJwt(builder.Configuration);

builder.Services.ConfigureCors(builder.Configuration);

builder.Services
    .AddOptions<ServiceUrlsOptions>()
    .Bind(builder.Configuration.GetSection(ServiceUrlsOptions.SectionName))
    .Validate(o => Uri.TryCreate(o.UserServiceUrl, UriKind.Absolute, out _), "UserServiceUrl must be a valid URI.")
    .Validate(o => Uri.TryCreate(o.ServicesServiceUrl, UriKind.Absolute, out _), "ServicesServiceUrl must be a valid URI.")
    .ValidateOnStart();

builder.Services.AddHttpClient<IUsersClient, UsersClient>((sp, client) =>
{
    var urls = sp.GetRequiredService<IOptions<ServiceUrlsOptions>>().Value;
    client.BaseAddress = new Uri(urls.UserServiceUrl);
});

builder.Services.AddHttpClient<IServicesClient, ServicesClient>((sp, client) =>
{
    var urls = sp.GetRequiredService<IOptions<ServiceUrlsOptions>>().Value;
    client.BaseAddress = new Uri(urls.ServicesServiceUrl);
});

builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddControllers()
    .AddApplicationPart(typeof(Auth.Controllers.AuthController).Assembly);

builder.Services.AddFluentValidationAutoValidation();

builder.Services.AddValidatorsFromAssembly(typeof(MappingProfile).Assembly);

builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddMaps(typeof(MappingProfile).Assembly);
});

var app = builder.Build();

app.UseHttpsRedirection();
app.UseCors(AppConstants.CorsPolicy);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
