using System.Globalization;
using Microsoft.EntityFrameworkCore;
using WedInvite.Web.Infrastructure;
using WedInvite.Web.Models;

namespace WedInvite.Web.Data;

public static class MaintenanceCommands
{
    private static readonly string[] Verbs = ["migrate", "add-guest", "list-guests"];

    public static async Task<bool> TryRunAsync(WebApplication app, string[] args)
    {
        if (args.Length == 0 || !Verbs.Contains(args[0], StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WeddingDbContext>();

        switch (args[0].ToLowerInvariant())
        {
            case "migrate":
                await db.Database.MigrateAsync();
                Console.WriteLine("Migrations applied.");
                break;

            case "add-guest":
                await AddGuestAsync(db, args);
                break;

            case "list-guests":
                await ListGuestsAsync(db);
                break;
        }

        return true;
    }

    private static async Task AddGuestAsync(WeddingDbContext db, string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine(
                """
                usage: add-guest "<name>" [--salutation X] [--slug anh-hung]
                                          [--venue Groom|Bride]
                                          [--at 2026-11-21T16:00] [--seats N]
                                          [--message "..."]
                """);
            return;
        }

        var guest = new Guest
        {
            Slug = SlugGenerator.Create(),
            Slug2 = SlugGenerator.Create(),
            DisplayName = args[1],
        };

        for (var i = 2; i + 1 < args.Length; i += 2)
        {
            var value = args[i + 1];
            switch (args[i].TrimStart('-').ToLowerInvariant())
            {
                case "salutation":
                    guest.Salutation = value;
                    break;
                case "slug":
                    guest.Slug = value.Trim().ToLowerInvariant();
                    break;
                case "venue":
                    guest.InvitedVenue = Enum.Parse<VenueSide>(value, ignoreCase: true);
                    break;
                case "at":
                    guest.InvitedAt = new DateTimeOffset(
                        DateTime.Parse(value, CultureInfo.InvariantCulture),
                        VietnameseDate.IndochinaTime);
                    break;
                case "seats":
                    guest.InvitedSeats = int.Parse(value, CultureInfo.InvariantCulture);
                    break;
                case "message":
                    guest.PersonalMessage = value;
                    break;
            }
        }

        db.Guests.Add(guest);
        await db.SaveChangesAsync();

        Console.WriteLine($"{guest.FullAddress}  ->  /wedding/invitation/{guest.Slug}");
    }

    private static async Task ListGuestsAsync(WeddingDbContext db)
    {
        var guests = await db.Guests
            .AsNoTracking()
            .Include(g => g.Rsvp)
            .OrderBy(g => g.DisplayName)
            .ToListAsync();

        Console.WriteLine($"{guests.Count} guest(s)");
        Console.WriteLine();

        foreach (var guest in guests)
        {
            var reply = guest.Rsvp is null
                ? "—"
                : $"{guest.Rsvp.Attending} ({guest.Rsvp.Seats})";

            var when = guest.InvitedAt is null
                ? "—"
                : $"{VietnameseDate.DayAndMonth(guest.InvitedAt.Value)} {VietnameseDate.Time(guest.InvitedAt.Value)}";

            Console.WriteLine(
                $"  {guest.Slug,-16} {guest.FullAddress,-30} {guest.InvitedVenue,-6} {when,-12} {reply}");
        }
    }
}
