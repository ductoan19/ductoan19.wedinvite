using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WedInvite.Web.Data;
using WedInvite.Web.Models;
using WedInvite.Web.Options;

namespace WedInvite.Web.Services;

public sealed class InvitationService(
    WeddingDbContext db,
    IOptions<WeddingOptions> wedding,
    TimeProvider clock) : IInvitationService
{
    private const int WishWallLimit = 200;

    private readonly WeddingOptions _wedding = wedding.Value;

    public async Task<InvitationViewModel> GetInvitationAsync(
        string? slug, CancellationToken ct = default)
    {
        var guest = await FindGuestAsync(slug, tracked: false, ct);

        return new InvitationViewModel
        {
            Wedding = _wedding,
            Guest = guest,
            ExistingRsvp = guest?.Rsvp,
            Wishes = await GetWishesAsync(ct),
        };
    }

    public async Task<IReadOnlyList<Wish>> GetWishesAsync(CancellationToken ct = default) =>
        await db.Wishes
            .AsNoTracking()
            .Where(w => !w.IsHidden)
            .OrderByDescending(w => w.CreatedAt)
            .Take(WishWallLimit)
            .ToListAsync(ct);

    public async Task SaveRsvpAsync(RsvpForm form, string? slug, CancellationToken ct = default)
    {
        var guest = await FindGuestAsync(slug, tracked: true, ct);
        var now = clock.GetUtcNow();

        var rsvp = guest?.Rsvp;
        if (rsvp is null)
        {
            rsvp = new Rsvp { GuestId = guest?.Id, CreatedAt = now };
            db.Rsvps.Add(rsvp);
        }
        else
        {
            rsvp.UpdatedAt = now;
        }

        rsvp.Name = form.Name.Trim();
        rsvp.Attending = form.Attending!.Value;
        rsvp.Seats = form.Attending == AttendanceStatus.No ? 0 : form.Seats;
        rsvp.Note = string.IsNullOrWhiteSpace(form.Note) ? null : form.Note.Trim();

        await db.SaveChangesAsync(ct);
    }

    public async Task AddWishAsync(WishForm form, string? slug, CancellationToken ct = default)
    {
        var guest = await FindGuestAsync(slug, tracked: false, ct);

        db.Wishes.Add(new Wish
        {
            GuestId = guest?.Id,
            Name = form.Name.Trim(),
            Message = form.Message.Trim(),
            CreatedAt = clock.GetUtcNow(),
        });

        await db.SaveChangesAsync(ct);
    }

    private async Task<Guest?> FindGuestAsync(string? slug, bool tracked, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            return null;
        }

        var query = db.Guests.Include(g => g.Rsvp).AsQueryable();
        if (!tracked)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(g => g.Slug == slug || g.Slug2 == slug, ct);
    }
}
