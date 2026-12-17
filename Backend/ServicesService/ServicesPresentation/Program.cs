using DotNetEnv;
using ServicesPresentation.Extensions;
using Service.Constants;
using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);

if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SERVICES_DB_CONNECTION")))
{
    Env.Load();
}

builder.Services.ConfigureJwt();

builder.Services.ConfigureCors(builder.Configuration);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(8080, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http1;
    });

    options.ListenAnyIP(8081, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

builder.Services.ConfigureSqlContext();

builder.Services.ConfigureMassTransit();

builder.Services.ConfigureRepository();
builder.Services.ConfigureService();

builder.Services.AddGrpc();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddControllers();

builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddMaps(typeof(Service.Mapping.MappingProfile).Assembly);
});

var app = builder.Build();


app.UseHttpsRedirection();
app.UseCors(AppConstants.CorsPolicy);

app.UseAuthentication();
app.UseAuthorization();

app.MapGrpcService<ServicesPresentation.Grpc.TimeSegmentsGrpcService>();
app.MapControllers();

app.Run();
