namespace WedInvite.Web.Infrastructure;

public static class MediaCachingMiddleware
{
    private const string CacheControl = "public, max-age=604800";

    private static readonly string[] MediaPaths = ["/assets", "/images", "/musics"];

    // MapStaticAssets serves everything with revalidation-only caching because the
    // tag helpers are not emitting fingerprinted URLs here. The photos and audio
    // are content-stable, so they get the week-long lifetime the old nginx
    // `expires 7d` gave them; CSS and JS stay on ETag revalidation.
    public static IApplicationBuilder UseMediaCaching(this IApplicationBuilder app) =>
        app.Use(static async (context, next) =>
        {
            if (IsMedia(context.Request.Path))
            {
                context.Response.OnStarting(static state =>
                {
                    var response = ((HttpContext)state).Response;
                    if (response.StatusCode is StatusCodes.Status200OK
                        or StatusCodes.Status206PartialContent)
                    {
                        response.Headers.CacheControl = CacheControl;
                    }

                    return Task.CompletedTask;
                }, context);
            }

            await next(context);
        });

    private static bool IsMedia(PathString path) =>
        MediaPaths.Any(prefix => path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase));
}
