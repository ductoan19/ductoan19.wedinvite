using System.ComponentModel.DataAnnotations;

namespace WedInvite.Web.Models;

public sealed class Guest
{
    public int Id { get; set; }

    [Required]
    [MaxLength(32)]
    public string Slug { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    public string DisplayName { get; set; } = string.Empty;

    [MaxLength(40)]
    public string? Salutation { get; set; }

    [MaxLength(120)]
    public string? DisplayName2 { get; set; }

    public DateTimeOffset? InvitedAt { get; set; }

    public VenueSide InvitedVenue { get; set; } = VenueSide.Groom;

    [Range(0, 20)]
    public int InvitedSeats { get; set; } = 1;

    [MaxLength(500)]
    public string? PersonalMessage { get; set; }

    [MaxLength(500)]
    public string? PersonalMessage2 { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public Rsvp? Rsvp { get; set; }

    public ICollection<Wish> Wishes { get; set; } = [];

    /// <summary>Cover page: always the primary name.</summary>
    public string FullAddress => Address(DisplayName);

    /// <summary>Inside pages: the secondary name when set, otherwise the primary.</summary>
    public string DetailAddress =>
        Address(string.IsNullOrWhiteSpace(DisplayName2) ? DisplayName : DisplayName2);

    /// <summary>Inside pages: the secondary message when set, otherwise the primary.</summary>
    public string? DetailMessage =>
        string.IsNullOrWhiteSpace(PersonalMessage2) ? PersonalMessage : PersonalMessage2;

    private string Address(string name) =>
        string.IsNullOrWhiteSpace(Salutation) ? name : $"{Salutation} {name}";
}
