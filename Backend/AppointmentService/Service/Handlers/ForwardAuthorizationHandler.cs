using Microsoft.AspNetCore.Http;

namespace Service.Handlers
{
    public sealed class ForwardAuthorizationHandler(IHttpContextAccessor httpContextAccessor) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (!request.Headers.Contains("Authorization"))
            {
                var context = httpContextAccessor.HttpContext;
                var authHeader = context?.Request.Headers.TryGetValue("Authorization", out var values) == true
                    ? values.ToString()
                    : null;

                if (!string.IsNullOrWhiteSpace(authHeader))
                {
                    request.Headers.TryAddWithoutValidation("Authorization", authHeader);
                }
                else if (context?.Request.Cookies.TryGetValue("AuthToken", out var cookieToken) == true && !string.IsNullOrWhiteSpace(cookieToken))
                {
                    var bearerValue = cookieToken.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                        ? cookieToken
                        : $"Bearer {cookieToken}";

                    request.Headers.TryAddWithoutValidation("Authorization", bearerValue);
                }
            }

            return base.SendAsync(request, cancellationToken);
        }
    }
}
