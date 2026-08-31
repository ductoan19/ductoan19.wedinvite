using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace WedInvite.Web.Models;

public sealed record FormResult
{
    public bool Success { get; init; }

    public string Message { get; init; } = string.Empty;

    public bool Celebrate { get; init; }

    public IReadOnlyList<Wish> Wishes { get; init; } = [];

    public static FormResult Ok(string message, bool celebrate = false) =>
        new() { Success = true, Message = message, Celebrate = celebrate };

    public static FormResult Invalid(ModelStateDictionary modelState)
    {
        const string Generic = "Có lỗi xảy ra, bạn thử lại nhé.";

        if (modelState.TryGetValue(nameof(RsvpForm.Website), out var honeypot)
            && honeypot.Errors.Count > 0)
        {
            return new FormResult { Message = Generic };
        }

        var first = modelState.Values
            .SelectMany(static v => v.Errors)
            .Select(static e => e.ErrorMessage)
            .FirstOrDefault(static m => !string.IsNullOrWhiteSpace(m));

        return new FormResult { Message = first ?? Generic };
    }
}
