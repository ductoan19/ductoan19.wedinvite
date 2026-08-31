using WedInvite.Web.Models;

namespace WedInvite.Web.Services;

public interface IGuestImportService
{
    Task<GuestImportResult> ImportAsync(byte[] csv, CancellationToken ct = default);

    byte[] BuildTemplate();
}
