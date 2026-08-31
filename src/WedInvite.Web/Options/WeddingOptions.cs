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
        new(2026, 11, 22, 11, 0, 0, TimeSpan.FromHours(7));

    public VenueSide CeremonyVenue { get; set; } = VenueSide.Groom;

    public string LunarDate { get; set; } = string.Empty;

    public DateTimeOffset RsvpBy { get; set; } =
        new(2026, 11, 5, 23, 59, 0, TimeSpan.FromHours(7));

    public ParentsOptions GroomParents { get; set; } = new();

    public ParentsOptions BrideParents { get; set; } = new();

    public VenueOptions GroomVenue { get; set; } = new();

    public VenueOptions BrideVenue { get; set; } = new();

    public BankAccountOptions GroomBank { get; set; } = new();

    public BankAccountOptions BrideBank { get; set; } = new();

    public string QuizAnswer { get; set; } = "groom";

    public IReadOnlyList<string> Salutations { get; set; } = [];

    // Empty by default: configuration binding appends to a pre-populated
    // collection instead of replacing it, which would duplicate every slot.
    public IReadOnlyList<InviteSlotOptions> InviteSlots { get; set; } = [];

    public string CoupleNames => $"{GroomName} & {BrideName}";

    public VenueOptions VenueFor(VenueSide side) =>
        side == VenueSide.Bride ? BrideVenue : GroomVenue;

    public IReadOnlyList<VenueOptions> AllVenues => [GroomVenue, BrideVenue];

    /// <summary>People to ring for one side. Entries without a number are left out:
    /// a contact row with no phone is not a contact.</summary>
    public IReadOnlyList<ContactEntry> ContactsFor(VenueSide side)
    {
        var isGroom = side == VenueSide.Groom;
        var parents = isGroom ? GroomParents : BrideParents;

        ContactEntry[] candidates =
        [
            new(isGroom ? "Chú rể" : "Cô dâu", isGroom ? GroomName : BrideName,
                isGroom ? GroomPhone : BridePhone),
            new("Bố", parents.Father, parents.FatherPhone),
            new("Mẹ", parents.Mother, parents.MotherPhone),
        ];

        return [.. candidates.Where(static c =>
            !string.IsNullOrWhiteSpace(c.Name) && !string.IsNullOrWhiteSpace(c.Phone))];
    }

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

    public string FatherPhone { get; set; } = string.Empty;

    public string Mother { get; set; } = string.Empty;

    public string MotherPhone { get; set; } = string.Empty;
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
