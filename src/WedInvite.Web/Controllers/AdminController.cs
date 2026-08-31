using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using WedInvite.Web.Infrastructure;
using WedInvite.Web.Services;

namespace WedInvite.Web.Controllers;

[ServiceFilter<AdminKeyFilter>]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminController(IAdminService admin) : Controller
{
    private const string CsvContentType = "text/csv; charset=utf-8";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await admin.GetOverviewAsync(ct));

    [HttpGet]
    public async Task<IActionResult> RsvpCsv(CancellationToken ct)
    {
        var rows = await admin.GetAllRsvpsAsync(ct);

        var bytes = CsvWriter.Write(
            ["slug", "guest", "name", "attending", "seats", "note", "created_at", "updated_at"],
            rows.Select(r => new[]
            {
                r.Guest?.Slug ?? string.Empty,
                r.Guest?.FullAddress ?? string.Empty,
                r.Name,
                r.Attending.ToString(),
                r.Seats.ToString(CultureInfo.InvariantCulture),
                r.Note ?? string.Empty,
                Local(r.CreatedAt),
                r.UpdatedAt is null ? string.Empty : Local(r.UpdatedAt.Value),
            }));

        return File(bytes, CsvContentType, "rsvp.csv");
    }

    [HttpGet]
    public async Task<IActionResult> WishesCsv(CancellationToken ct)
    {
        var rows = await admin.GetAllWishesAsync(ct);

        var bytes = CsvWriter.Write(
            ["guest", "name", "message", "hidden", "created_at"],
            rows.Select(w => new[]
            {
                w.Guest?.FullAddress ?? string.Empty,
                w.Name,
                w.Message,
                w.IsHidden ? "yes" : string.Empty,
                Local(w.CreatedAt),
            }));

        return File(bytes, CsvContentType, "wishes.csv");
    }

    [HttpGet]
    public async Task<IActionResult> GuestsCsv(CancellationToken ct)
    {
        var guests = await admin.GetAllGuestsAsync(ct);
        var root = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";

        var bytes = CsvWriter.Write(
            ["slug", "salutation", "name", "name2", "venue", "invited_at", "seats",
             "message", "message2", "link"],
            guests.Select(g => new[]
            {
                g.Slug,
                g.Salutation ?? string.Empty,
                g.DisplayName,
                g.DisplayName2 ?? string.Empty,
                g.InvitedVenue.ToString(),
                g.InvitedAt is null ? string.Empty : Local(g.InvitedAt.Value),
                g.InvitedSeats?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                g.PersonalMessage ?? string.Empty,
                g.PersonalMessage2 ?? string.Empty,
                $"{root}/invitation/{g.Slug}",
            }));

        return File(bytes, CsvContentType, "guests.csv");
    }

    private static string Local(DateTimeOffset value) =>
        VietnameseDate.Local(value).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}
