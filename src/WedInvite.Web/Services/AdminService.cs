using System.Globalization;
using Microsoft.EntityFrameworkCore;
using WedInvite.Web.Data;
using WedInvite.Web.Models;

namespace WedInvite.Web.Services;

public sealed class AdminService(WeddingDbContext db) : IAdminService
{
    public async Task<AdminViewModel> GetOverviewAsync(CancellationToken ct = default) => new()
    {
        Guests = await GetAllGuestsAsync(ct),
        AnonymousRsvps = await db.Rsvps
            .AsNoTracking()
            .Where(r => r.GuestId == null)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct),
        WishCount = await db.Wishes.CountAsync(ct),
        HiddenWishCount = await db.Wishes.CountAsync(w => w.IsHidden, ct),
    };

    public async Task<IReadOnlyList<Rsvp>> GetAllRsvpsAsync(CancellationToken ct = default) =>
        await db.Rsvps
            .AsNoTracking()
            .Include(r => r.Guest)
            .OrderBy(r => r.Id)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Wish>> GetAllWishesAsync(CancellationToken ct = default) =>
        await db.Wishes
            .AsNoTracking()
            .Include(w => w.Guest)
            .OrderBy(w => w.Id)
            .ToListAsync(ct);

    private static readonly StringComparer VietnameseOrder =
        StringComparer.Create(CultureInfo.GetCultureInfo("vi-VN"), ignoreCase: true);

    public async Task<IReadOnlyList<Guest>> GetAllGuestsAsync(CancellationToken ct = default)
    {
        var guests = await db.Guests
            .AsNoTracking()
            .Include(g => g.Rsvp)
            .ToListAsync(ct);

        return [.. guests.OrderBy(g => g.FullAddress, VietnameseOrder)];
    }
}
