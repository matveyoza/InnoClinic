using DotNetEnv;
using ServicesPresentation.Extensions;
using Service.Constants;

var builder = WebApplication.CreateBuilder(args);

if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SERVICES_DB_CONNECTION")))
{
    Env.Load();
}

builder.Services.ConfigureJwt();

builder.Services.ConfigureCors(builder.Configuration);

builder.Services.ConfigureSqlContext();

builder.Services.ConfigureMassTransit();

builder.Services.ConfigureRepository();
builder.Services.ConfigureService();

builder.Services.AddControllers();

builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddMaps(typeof(Service.Mapping.MappingProfile).Assembly);
});

var app = builder.Build();


app.UseHttpsRedirection();
app.UseCors(AppConstants.CorsPolicy);

app.UseAuthorization();

app.MapControllers();

app.Run();
