using Microsoft.EntityFrameworkCore;
using WedInvite.Web.Data;
using WedInvite.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
    options.Limits.MaxRequestBodySize = 64 * 1024);

builder.Services
    .AddWeddingOptions(builder.Configuration)
    .AddWeddingPersistence(builder.Configuration)
    .AddWeddingServices()
    .AddCloudflareForwardedHeaders()
    .AddFormRateLimiting()
    .AddSlugRouting()
    .AddVietnameseTextEncoding();

builder.Services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");
builder.Services.AddControllersWithViews();

var app = builder.Build();

if (await MaintenanceCommands.TryRunAsync(app, args))
{
    return;
}

// Must run before anything that reads the path, routing included, so the
// /wedding prefix cloudflared passes through is stripped exactly once.
app.UsePathBase("/wedding");

// Must precede UseRateLimiter so the limiter partitions on the visitor's IP
// rather than on cloudflared's loopback address.
app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/error");
    app.UseStatusCodePagesWithReExecute("/error/{0}");
}

// No HTTPS redirect and no HSTS: Cloudflare terminates TLS and Kestrel serves
// plain HTTP on the loopback, so redirecting here would loop.
app.UseMediaCaching();
app.UseRouting();
app.UseRateLimiter();

app.MapStaticAssets();

app.MapHealthChecks("/health");

app.MapControllerRoute(
    name: "personalised-invitation",
    pattern: "invitation/{customerId:slug}",
    defaults: new { controller = "Invitation", action = "Personalised" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Invitation}/{action=Index}/{id?}");

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<WeddingDbContext>().Database.MigrateAsync();
}

app.Run();
