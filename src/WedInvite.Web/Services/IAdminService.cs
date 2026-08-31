using WedInvite.Web.Models;

namespace WedInvite.Web.Services;

public interface IAdminService
{
    Task<AdminViewModel> GetOverviewAsync(CancellationToken ct = default);

    Task<IReadOnlyList<Rsvp>> GetAllRsvpsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<Wish>> GetAllWishesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<Guest>> GetAllGuestsAsync(CancellationToken ct = default);
}
