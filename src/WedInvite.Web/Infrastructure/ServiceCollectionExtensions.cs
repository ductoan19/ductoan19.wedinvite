using System.Net;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.WebEncoders;
using WedInvite.Web.Data;
using WedInvite.Web.Options;
using WedInvite.Web.Services;

namespace WedInvite.Web.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddWeddingOptions(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<WeddingOptions>(
            configuration.GetSection(WeddingOptions.SectionName));

        services.Configure<AdminOptions>(
            configuration.GetSection(AdminOptions.SectionName));

        return services;
    }

    public static IServiceCollection AddWeddingPersistence(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<WeddingDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Wedding"),
                sql => sql.EnableRetryOnFailure()));

        // Antiforgery tokens are signed with these keys. The default key ring
        // lives under $HOME, which the unit's ProtectHome=true makes unreachable,
        // so every form post would fail with 400 after a restart.
        services.AddDataProtection()
            .PersistKeysToDbContext<WeddingDbContext>()
            .SetApplicationName("wedinvite");

        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

        return services;
    }

    public static IServiceCollection AddWeddingServices(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IInvitationService, InvitationService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IGuestAdminService, GuestAdminService>();
        services.AddScoped<IGuestImportService, GuestImportService>();
        services.AddScoped<Controllers.AdminKeyFilter>();

        return services;
    }

    // Vietnamese text is inside the ranges below; without this the HTML encoder
    // emits every diacritic as a numeric entity and roughly doubles page size.
    public static IServiceCollection AddVietnameseTextEncoding(this IServiceCollection services)
    {
        services.Configure<WebEncoderOptions>(options =>
            options.TextEncoderSettings = new TextEncoderSettings(
                UnicodeRanges.BasicLatin,
                UnicodeRanges.Latin1Supplement,
                UnicodeRanges.LatinExtendedA,
                UnicodeRanges.LatinExtendedB,
                UnicodeRanges.LatinExtendedAdditional,
                UnicodeRanges.CjkUnifiedIdeographs));

        return services;
    }

    public static IServiceCollection AddCloudflareForwardedHeaders(this IServiceCollection services)
    {
        // Without this every request appears to come from cloudflared on
        // 127.0.0.1 and the rate limiter below partitions all visitors into a
        // single bucket.
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders =
                ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardedForHeaderName = "CF-Connecting-IP";
            options.KnownProxies.Add(IPAddress.Loopback);
            options.KnownProxies.Add(IPAddress.IPv6Loopback);
        });

        return services;
    }

    public static IServiceCollection AddFormRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(RateLimitPolicies.Forms, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                    }));
        });

        return services;
    }

    public static IServiceCollection AddSlugRouting(this IServiceCollection services)
    {
        services.Configure<RouteOptions>(options =>
            options.ConstraintMap[SlugRouteConstraint.Name] = typeof(SlugRouteConstraint));

        return services;
    }
}
