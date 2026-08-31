using WedInvite.Web.Models;

namespace WedInvite.Web.Services;

public interface IInvitationService
{
    Task<InvitationViewModel> GetInvitationAsync(string? slug, CancellationToken ct = default);

    Task<IReadOnlyList<Wish>> GetWishesAsync(CancellationToken ct = default);

    Task SaveRsvpAsync(RsvpForm form, string? slug, CancellationToken ct = default);

    Task AddWishAsync(WishForm form, string? slug, CancellationToken ct = default);
}
