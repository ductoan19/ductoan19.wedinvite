using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WedInvite.Web.Models;
using WedInvite.Web.Services;

namespace WedInvite.Web.Controllers;

public sealed class InvitationController(IInvitationService invitations) : Controller
{
    private const string ViewName = "Index";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(ViewName, await invitations.GetInvitationAsync(null, ct));

    // An unknown slug falls back to the generic invitation rather than 404:
    // these links get pasted into Zalo and Messenger, which mangle trailing
    // characters.
    [HttpGet]
    public async Task<IActionResult> Personalised(string customerId, CancellationToken ct) =>
        View(ViewName, await invitations.GetInvitationAsync(customerId, ct));

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(RateLimitPolicies.Forms)]
    public async Task<IActionResult> Rsvp(RsvpForm form, string? customerId, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return PartialView("_RsvpResult", FormResult.Invalid(ModelState));
        }

        await invitations.SaveRsvpAsync(form, customerId, ct);

        return PartialView("_RsvpResult", FormResult.Ok(
            "Cảm ơn bạn đã xác nhận! 🌿",
            celebrate: form.Attending == AttendanceStatus.Yes));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(RateLimitPolicies.Forms)]
    public async Task<IActionResult> Wish(WishForm form, string? customerId, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return PartialView("_WishResult", FormResult.Invalid(ModelState));
        }

        await invitations.AddWishAsync(form, customerId, ct);

        return PartialView("_WishResult", FormResult.Ok("Cảm ơn lời chúc của bạn! 💌") with
        {
            Wishes = await invitations.GetWishesAsync(ct),
        });
    }
}
