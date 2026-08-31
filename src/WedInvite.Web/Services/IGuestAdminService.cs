using WedInvite.Web.Models;

namespace WedInvite.Web.Services;

public interface IGuestAdminService
{
    Task<Guest?> FindAsync(int id, CancellationToken ct = default);

    Task<(GuestSaveResult Result, Guest? Guest)> CreateAsync(
        GuestForm form, CancellationToken ct = default);

    Task<GuestSaveResult> UpdateAsync(GuestForm form, CancellationToken ct = default);

    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
