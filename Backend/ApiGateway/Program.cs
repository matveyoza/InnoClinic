using ApiGateway.Constants;
using ApiGateway.Extensions;
using DotNetEnv;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);
Env.Load();

builder.Configuration
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("ocelot.json", optional: false, reloadOnChange: true)
    .AddEnvironmentVariables();

builder.Services.ConfigureJwt();

builder.Services.ConfigureCors(builder.Configuration);

builder.Services.AddOcelot(builder.Configuration);

builder.Services.AddGrpc();

var app = builder.Build();

app.UseCors(AppConstants.CorsPolicy);

app.UseGrpcWeb();

app.UseAuthentication();
app.UseAuthorization();

await app.UseOcelot();

app.Run();