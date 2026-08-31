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

    public DateTimeOffset? InvitedAt { get; set; }

    public VenueSide InvitedVenue { get; set; } = VenueSide.Groom;

    [Range(0, 20)]
    public int InvitedSeats { get; set; } = 1;

    [MaxLength(500)]
    public string? PersonalMessage { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public Rsvp? Rsvp { get; set; }

    public ICollection<Wish> Wishes { get; set; } = [];

    public string FullAddress =>
        string.IsNullOrWhiteSpace(Salutation) ? DisplayName : $"{Salutation} {DisplayName}";
}
