using WedInvite.Web.Options;

namespace WedInvite.Web.Models;

public sealed class InvitationViewModel
{
    public required WeddingOptions Wedding { get; init; }

    public Guest? Guest { get; init; }

    public IReadOnlyList<Wish> Wishes { get; init; } = [];

    public Rsvp? ExistingRsvp { get; init; }

    public bool IsPersonalised => Guest is not null;

    public VenueOptions CeremonyVenue => Wedding.VenueFor(Wedding.CeremonyVenue);

    public bool ShowPersonalParty => Guest?.InvitedAt is not null;

    public DateTimeOffset? PartyAt => Guest?.InvitedAt;

    public VenueOptions? PartyVenue =>
        Guest is null ? null : Wedding.VenueFor(Guest.InvitedVenue);

    public DateTimeOffset CountdownTarget => Guest?.InvitedAt ?? Wedding.CeremonyAt;
}
