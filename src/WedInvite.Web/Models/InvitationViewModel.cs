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

    /// <summary>Bride-side guests see the Lễ Vu Quy on the event slide; everyone
    /// else, the general invitation included, sees the Lễ Thành Hôn.</summary>
    public bool ShowVuQuy => Guest?.InvitedVenue == VenueSide.Bride;

    public DateTimeOffset EventAt => ShowVuQuy ? Wedding.VuQuyAt : Wedding.CeremonyAt;

    public VenueOptions EventVenue => ShowVuQuy ? Wedding.VuQuyVenue : CeremonyVenue;

    public bool ShowPersonalParty => Guest?.InvitedAt is not null;

    public DateTimeOffset? PartyAt => Guest?.InvitedAt;

    public VenueOptions? PartyVenue =>
        Guest is null ? null : Wedding.VenueFor(Guest.InvitedVenue);

    public DateTimeOffset CountdownTarget => Guest?.InvitedAt ?? Wedding.CeremonyAt;
}
