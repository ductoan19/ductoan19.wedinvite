using Microsoft.EntityFrameworkCore;
using WedInvite.Web.Data;
using WedInvite.Web.Infrastructure;
using WedInvite.Web.Models;

namespace WedInvite.Web.Services;

public sealed class GuestAdminService(WeddingDbContext db, TimeProvider clock) : IGuestAdminService
{
    private const int SlugAttempts = 5;

    public async Task<Guest?> FindAsync(int id, CancellationToken ct = default) =>
        await db.Guests.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id, ct);

    public async Task<(GuestSaveResult Result, Guest? Guest)> CreateAsync(
        GuestForm form, CancellationToken ct = default)
    {
        var slug = Normalise(form.Slug);

        if (slug is null)
        {
            slug = await GenerateSlugAsync(ct);
        }
        else if (await SlugTakenAsync(slug, excludingId: null, ct))
        {
            return (GuestSaveResult.SlugTaken, null);
        }

        var guest = new Guest
        {
            Slug = slug,
            Slug2 = await GenerateSlugAsync(ct),
            CreatedAt = clock.GetUtcNow(),
        };
        Apply(form, guest);

        db.Guests.Add(guest);
        await db.SaveChangesAsync(ct);

        return (GuestSaveResult.Saved, guest);
    }

    public async Task<GuestSaveResult> UpdateAsync(GuestForm form, CancellationToken ct = default)
    {
        var guest = await db.Guests.FirstOrDefaultAsync(g => g.Id == form.Id, ct);
        if (guest is null)
        {
            return GuestSaveResult.NotFound;
        }

        var slug = Normalise(form.Slug);
        if (slug is not null && !string.Equals(slug, guest.Slug, StringComparison.Ordinal))
        {
            if (await SlugTakenAsync(slug, guest.Id, ct))
            {
                return GuestSaveResult.SlugTaken;
            }

            guest.Slug = slug;
        }

        Apply(form, guest);
        await db.SaveChangesAsync(ct);

        return GuestSaveResult.Saved;
    }

    public async Task<bool> SetInvitedAsync(int id, bool invited, CancellationToken ct = default)
    {
        var guest = await db.Guests.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (guest is null)
        {
            return false;
        }

        guest.Invited = invited;
        await db.SaveChangesAsync(ct);

        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var guest = await db.Guests.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (guest is null)
        {
            return false;
        }

        db.Guests.Remove(guest);
        await db.SaveChangesAsync(ct);

        return true;
    }

    private static void Apply(GuestForm form, Guest guest)
    {
        guest.Salutation = Trimmed(form.Salutation);
        guest.DisplayName = form.DisplayName.Trim();
        guest.DisplayName2 = Trimmed(form.DisplayName2);
        guest.InvitedSeats = form.InvitedSeats;
        guest.InvitedVenue = form.InvitedVenue;
        guest.PersonalMessage = Trimmed(form.PersonalMessage);
        guest.PersonalMessage2 = Trimmed(form.PersonalMessage2);
        guest.InvitedAt = form.InvitedAt is null
            ? null
            : new DateTimeOffset(form.InvitedAt.Value, VietnameseDate.IndochinaTime);
    }

    private static string? Trimmed(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Normalise(string? slug) =>
        string.IsNullOrWhiteSpace(slug) ? null : slug.Trim().ToLowerInvariant();

    // Both columns share one URL space: either one opens the invitation.
    private Task<bool> SlugTakenAsync(string slug, int? excludingId, CancellationToken ct) =>
        db.Guests.AnyAsync(g => (g.Slug == slug || g.Slug2 == slug) && g.Id != excludingId, ct);

    private async Task<string> GenerateSlugAsync(CancellationToken ct)
    {
        for (var attempt = 0; attempt < SlugAttempts; attempt++)
        {
            var slug = SlugGenerator.Create();
            if (!await SlugTakenAsync(slug, excludingId: null, ct))
            {
                return slug;
            }
        }

        throw new InvalidOperationException("Could not generate a unique guest slug.");
    }
}
