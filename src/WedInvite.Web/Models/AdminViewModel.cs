namespace WedInvite.Web.Models;

public sealed class AdminViewModel
{
    public IReadOnlyList<Guest> Guests { get; init; } = [];

    public IReadOnlyList<Rsvp> AnonymousRsvps { get; init; } = [];

    public int WishCount { get; init; }

    public int HiddenWishCount { get; init; }

    public IEnumerable<Rsvp> AllRsvps =>
        Guests.Where(static g => g.Rsvp is not null)
              .Select(static g => g.Rsvp!)
              .Concat(AnonymousRsvps);

    public int Replied => AllRsvps.Count();

    public int Yes => AllRsvps.Count(static r => r.Attending == AttendanceStatus.Yes);

    public int Tentative => AllRsvps.Count(static r => r.Attending == AttendanceStatus.Tentative);

    public int No => AllRsvps.Count(static r => r.Attending == AttendanceStatus.No);

    public int ExpectedHeads =>
        AllRsvps.Where(static r => r.Attending == AttendanceStatus.Yes).Sum(static r => r.Seats);

    public int AwaitingReply => Guests.Count(static g => g.Rsvp is null);

    public IEnumerable<IGrouping<Sitting, Guest>> Sittings =>
        Guests.GroupBy(static g => new Sitting(g.InvitedVenue, g.InvitedAt))
              .OrderBy(static g => g.Key.At ?? DateTimeOffset.MaxValue);
}

public readonly record struct Sitting(VenueSide Venue, DateTimeOffset? At);
