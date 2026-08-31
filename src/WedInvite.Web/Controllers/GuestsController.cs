using Microsoft.AspNetCore.Mvc;
using WedInvite.Web.Models;
using WedInvite.Web.Services;

namespace WedInvite.Web.Controllers;

[ServiceFilter<AdminKeyFilter>]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GuestsController(IAdminService admin, IGuestAdminService guests) : Controller
{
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

        return RedirectToAction(nameof(Index), new { key = CurrentKey });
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

        return RedirectToAction(nameof(Index), new { key = CurrentKey });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        TempData["Saved"] = await guests.DeleteAsync(id, ct)
            ? "Đã xoá khách mời."
            : "Không tìm thấy khách mời.";

        return RedirectToAction(nameof(Index), new { key = CurrentKey });
    }

    private string CurrentKey => Request.Query["key"].ToString();
}
