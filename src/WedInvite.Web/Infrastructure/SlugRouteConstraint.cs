using System.Text.RegularExpressions;

namespace WedInvite.Web.Infrastructure;

public sealed partial class SlugRouteConstraint : IRouteConstraint
{
    public const string Name = "slug";

    public static bool IsValid(string? slug) =>
        slug is not null && SlugPattern().IsMatch(slug);

    public bool Match(
        HttpContext? httpContext,
        IRouter? route,
        string routeKey,
        RouteValueDictionary values,
        RouteDirection routeDirection) =>
        values.TryGetValue(routeKey, out var raw) && IsValid(raw?.ToString());

    [GeneratedRegex(@"^[a-z0-9]([a-z0-9-]{1,30})?[a-z0-9]$", RegexOptions.CultureInvariant)]
    private static partial Regex SlugPattern();
}
