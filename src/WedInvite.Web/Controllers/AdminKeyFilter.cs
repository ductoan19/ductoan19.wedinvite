using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace WedInvite.Web.Controllers;

public sealed class AdminKeyFilter : IAsyncActionFilter
{
    private const string AdminKey = "tn2026";

    private const string CookieName = "wedding_admin";

    public async Task OnActionExecutionAsync(
        ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var request = context.HttpContext.Request;
        var supplied = request.Cookies[CookieName];
        if (supplied is null || !FixedTimeEquals(supplied, AdminKey))
        {
            context.Result = KeyPrompt(request, wrongKey: supplied is not null);
            return;
        }

        await next();
    }

    // Asks for the key once per device: the page stores the answer in a cookie
    // and reloads, so the next request passes the check above.
    private static ContentResult KeyPrompt(HttpRequest request, bool wrongKey)
    {
        var path = request.PathBase.HasValue ? request.PathBase.Value : "/";
        var question = wrongKey ? "Khoá không đúng, nhập lại khoá quản trị:" : "Nhập khoá quản trị:";

        return new ContentResult
        {
            StatusCode = StatusCodes.Status401Unauthorized,
            ContentType = "text/html; charset=utf-8",
            Content =
                $$"""
                <!doctype html>
                <html lang="vi">
                <head>
                    <meta charset="utf-8" />
                    <meta name="viewport" content="width=device-width, initial-scale=1" />
                    <meta name="robots" content="noindex, nofollow" />
                    <title>Wedding — quản trị</title>
                </head>
                <body>
                    <p id="msg"></p>
                    <script>
                        const key = prompt("{{question}}");
                        if (key) {
                            document.cookie = "{{CookieName}}=" + encodeURIComponent(key)
                                + "; path={{path}}; max-age=31536000; samesite=lax"
                                + (location.protocol === "https:" ? "; secure" : "");
                            location.replace(location.href);
                        } else {
                            document.getElementById("msg").textContent =
                                "Cần khoá quản trị để vào trang này. Tải lại trang để nhập.";
                        }
                    </script>
                </body>
                </html>
                """,
        };
    }

    private static bool FixedTimeEquals(string left, string right) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(left), Encoding.UTF8.GetBytes(right));
}
