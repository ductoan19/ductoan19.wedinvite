using WedInvite.Web.Models;

namespace WedInvite.Web.Options;

public sealed class WeddingOptions
{
    public const string SectionName = "Wedding";

    public string GroomName { get; set; } = "Đức Toàn";

    public string GroomPhone { get; set; } = string.Empty;

    public string BrideName { get; set; } = "Công Ngân";

    public string BridePhone { get; set; } = string.Empty;

    public DateTimeOffset CeremonyAt { get; set; } =
        new(2026, 11, 22, 10, 30, 0, TimeSpan.FromHours(7));

    public VenueSide CeremonyVenue { get; set; } = VenueSide.Groom;

    /// <summary>Lễ Vu Quy, held at the bride's house; shown instead of the
    /// ceremony to bride-side guests.</summary>
    public DateTimeOffset VuQuyAt { get; set; } =
        new(2026, 11, 22, 7, 0, 0, TimeSpan.FromHours(7));

    /// <summary>Where the Lễ Vu Quy is held. Not the same house as
    /// <see cref="BrideVenue"/>, which is where the bride-side party is.</summary>
    public VenueOptions VuQuyVenue { get; set; } = new();

    public string LunarDate { get; set; } = string.Empty;

    public DateTimeOffset RsvpBy { get; set; } =
        new(2026, 11, 10, 23, 59, 0, TimeSpan.FromHours(7));

    public ParentsOptions GroomParents { get; set; } = new();

    public ParentsOptions BrideParents { get; set; } = new();

    public VenueOptions GroomVenue { get; set; } = new();

    public VenueOptions BrideVenue { get; set; } = new();

    public BankAccountOptions GroomBank { get; set; } = new();

    public BankAccountOptions BrideBank { get; set; } = new();

    public string QuizAnswer { get; set; } = "groom";

    public string QuizAnswer2 { get; set; } = "bride";

    public IReadOnlyList<string> Salutations { get; set; } = [];

    // Empty by default: configuration binding appends to a pre-populated
    // collection instead of replacing it, which would duplicate every slot.
    public IReadOnlyList<InviteSlotOptions> InviteSlots { get; set; } = [];

    public string CoupleNames => "Toàn & Ngân";

    public VenueOptions VenueFor(VenueSide side) =>
        side == VenueSide.Bride ? BrideVenue : GroomVenue;

    public IReadOnlyList<VenueOptions> AllVenues => [GroomVenue, BrideVenue];

    /// <summary>Entries without a number are left out: a contact row with no phone
    /// is not a contact.</summary>
    public IReadOnlyList<ContactEntry> Contacts =>
    [
        .. new ContactEntry[]
        {
            new("Chú rể", GroomName, GroomPhone),
            new("Cô dâu", BrideName, BridePhone),
        }.Where(static c =>
            !string.IsNullOrWhiteSpace(c.Name) && !string.IsNullOrWhiteSpace(c.Phone)),
    ];

    public IEnumerable<DateTime> InviteSlotTimes =>
        InviteSlots
            .OrderBy(slot => slot.Date)
            .SelectMany(slot => Enumerable
                .Range(slot.FromHour, Math.Max(0, slot.ToHour - slot.FromHour + 1))
                .Select(hour => slot.Date.ToDateTime(new TimeOnly(hour, 0))));
}

public sealed class InviteSlotOptions
{
    public DateOnly Date { get; set; }

    public int FromHour { get; set; }

    public int ToHour { get; set; }
}

public sealed class ParentsOptions
{
    public string Father { get; set; } = string.Empty;

    public string Mother { get; set; } = string.Empty;
}

public sealed record ContactEntry(string Role, string Name, string Phone)
{
    /// <summary>tel: hrefs must not contain spaces or separators.</summary>
    public string TelHref =>
        "tel:" + new string([.. Phone.Where(static c => char.IsDigit(c) || c == '+')]);
}

public sealed class VenueOptions
{
    public string SideLabel { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string MapUrl { get; set; } = string.Empty;
}

public sealed class BankAccountOptions
{
    public string Title { get; set; } = string.Empty;

    public string Bank { get; set; } = string.Empty;

    public string Account { get; set; } = string.Empty;

    public string QrImage { get; set; } = string.Empty;
}
