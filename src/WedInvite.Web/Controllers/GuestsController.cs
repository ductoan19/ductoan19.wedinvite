using Microsoft.AspNetCore.Mvc;
using WedInvite.Web.Models;
using WedInvite.Web.Services;

namespace WedInvite.Web.Controllers;

[ServiceFilter<AdminKeyFilter>]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GuestsController(
    IAdminService admin,
    IGuestAdminService guests,
    IGuestImportService import) : Controller
{
    private const long MaxUploadBytes = 2 * 1024 * 1024;

    private const string SlugTakenMessage = "Mã mời này đã có khách khác dùng, bạn chọn mã khác nhé.";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await admin.GetAllGuestsAsync(ct));

    [HttpGet]
    public IActionResult Create() => View("Form", new GuestForm());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(GuestForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", form);
        }

        var (result, guest) = await guests.CreateAsync(form, ct);
        if (result == GuestSaveResult.SlugTaken)
        {
            ModelState.AddModelError(nameof(GuestForm.Slug), SlugTakenMessage);
            return View("Form", form);
        }

        TempData["Saved"] = $"Đã thêm {guest!.FullAddress} — mã mời {guest.Slug}";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var guest = await guests.FindAsync(id, ct);

        return guest is null
            ? NotFound()
            : View("Form", GuestForm.FromGuest(guest));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(GuestForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", form);
        }

        switch (await guests.UpdateAsync(form, ct))
        {
            case GuestSaveResult.NotFound:
                return NotFound();

            case GuestSaveResult.SlugTaken:
                ModelState.AddModelError(nameof(GuestForm.Slug), SlugTakenMessage);
                return View("Form", form);
        }

        TempData["Saved"] = $"Đã lưu thay đổi cho {form.DisplayName}";

        return RedirectToAction(nameof(Index));
    }

    // Posted by fetch from the list's "Đã mời" checkbox, so no redirect: a reload
    // would drop the search filter and scroll position.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetInvited(int id, bool invited, CancellationToken ct) =>
        await guests.SetInvitedAsync(id, invited, ct) ? NoContent() : NotFound();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        TempData["Saved"] = await guests.DeleteAsync(id, ct)
            ? "Đã xoá khách mời."
            : "Không tìm thấy khách mời.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Template()
    {
        return File(
            import.BuildTemplate(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "khach-moi-template.xlsx");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    // Kestrel caps request bodies at 64 KB globally; a guest list needs more.
    [RequestSizeLimit(MaxUploadBytes)]
    public async Task<IActionResult> Import(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            TempData["Saved"] = "Bạn chưa chọn file CSV.";
            return RedirectToAction(nameof(Index));
        }

        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);

        return View("ImportResult", await import.ImportAsync(buffer.ToArray(), ct));
    }
}
