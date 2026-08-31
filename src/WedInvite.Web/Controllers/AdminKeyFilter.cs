using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using WedInvite.Web.Options;

namespace WedInvite.Web.Controllers;

public sealed partial class AdminKeyFilter(
    IOptions<AdminOptions> admin,
    IHostEnvironment environment,
    ILogger<AdminKeyFilter> logger) : IAsyncActionFilter
{
    private const string KeyParameter = "key";

    private readonly AdminOptions _admin = admin.Value;

    public async Task OnActionExecutionAsync(
        ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (string.IsNullOrEmpty(_admin.Key))
        {
            LogMissingAdminKey(logger);
            context.Result = new StatusCodeResult(StatusCodes.Status503ServiceUnavailable);
            return;
        }

        var supplied = context.HttpContext.Request.Query[KeyParameter].ToString();
        if (!FixedTimeEquals(supplied, _admin.Key))
        {
            context.Result = Rejection(context.HttpContext.Request);
            return;
        }

        await next();
    }

    // Production answers 404 so probing cannot confirm the endpoint exists.
    // Development says what is missing, because a silent 404 reads as a broken route.
    private IActionResult Rejection(HttpRequest request)
    {
        if (!environment.IsDevelopment())
        {
            return new NotFoundResult();
        }

        var url = $"{request.PathBase}{request.Path}?{KeyParameter}={_admin.Key}";

        return new ContentResult
        {
            StatusCode = StatusCodes.Status401Unauthorized,
            ContentType = "text/plain; charset=utf-8",
            Content =
                $"""
                Trang quản trị cần khoá truy cập — admin pages require the admin key.

                Add the key as a query string:

                    {url}

                The key comes from Admin:Key (appsettings.Development.json here,
                the Admin__Key environment variable in production).

                In Production this same request answers 404 instead, so probing
                cannot confirm the endpoint exists.
                """,
        };
    }

    private static bool FixedTimeEquals(string left, string right) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(left), Encoding.UTF8.GetBytes(right));

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Admin:Key is not configured; refusing admin request.")]
    private static partial void LogMissingAdminKey(ILogger logger);
}
