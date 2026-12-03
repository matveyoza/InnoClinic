using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text.Json;

namespace AppointmentPresentation.Middleware
{
    public sealed class GlobalExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;

        public GlobalExceptionHandlingMiddleware(RequestDelegate next, ILogger<GlobalExceptionHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                await HandleExceptionAsync(context, ex);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            var (statusCode, message) = exception switch
            {
                ArgumentException or FormatException => (HttpStatusCode.BadRequest, exception.Message),

                UnauthorizedAccessException => (HttpStatusCode.Unauthorized, "Unauthorized."),

                KeyNotFoundException => (HttpStatusCode.NotFound, exception.Message),

                DbUpdateConcurrencyException or DbUpdateException => (HttpStatusCode.Conflict, "A database conflict occurred while saving changes."),

                OperationCanceledException when context.RequestAborted.IsCancellationRequested => ((HttpStatusCode)499, "Request was cancelled."),

                _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred.")
            };

            if ((int)statusCode >= 500)
            {
                _logger.LogError(exception, "Unhandled exception occurred while processing {Method} {Path}", context.Request.Method, context.Request.Path);
            }
            else
            {
                _logger.LogWarning(exception, "Handled exception ({StatusCode}) while processing {Method} {Path}", (int)statusCode, context.Request.Method, context.Request.Path);
            }

            if (context.Response.HasStarted)
            {
                _logger.LogWarning("Response has already started; skipping error body write.");
                return;
            }

            context.Response.Clear();
            context.Response.StatusCode = (int)statusCode;
            context.Response.ContentType = "application/json";

            var payload = new
            {
                status = (int)statusCode,
                message,
                traceId = context.TraceIdentifier
            };

            var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            await context.Response.WriteAsync(json);
        }
    }
}
