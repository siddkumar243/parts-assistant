using System.Security.Cryptography;
using System.Text;

namespace PartsApi.Middleware;

/// <summary>
/// Very simple API-key check for /api/* routes (header: X-Api-Key).
/// LEARNING-LEVEL protection only: a key shipped inside a browser app is not secret.
/// For real users you would use JWT / Microsoft Entra ID (Authentication + Authorization middleware).
/// </summary>
public sealed class ApiKeyMiddleware(RequestDelegate next, IConfiguration config)
{
    private const string HeaderName = "X-Api-Key";

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path;
        var needsKey = path.StartsWithSegments("/api") && !HttpMethods.IsOptions(context.Request.Method);

        if (needsKey)
        {
            var expected = config["Api:Key"];
            var provided = context.Request.Headers[HeaderName].ToString();

            if (string.IsNullOrEmpty(expected) || !FixedTimeEquals(expected, provided))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { title = "Unauthorized", detail = $"Missing or invalid {HeaderName} header." });
                return;
            }
        }

        await next(context);
    }

    // Constant-time comparison so response timing does not leak how many characters matched.
    private static bool FixedTimeEquals(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
}
