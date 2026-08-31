using System.ComponentModel.DataAnnotations;

namespace WedInvite.Web.Models;

public sealed class Rsvp
{
    public int Id { get; set; }

    public int? GuestId { get; set; }

    public Guest? Guest { get; set; }

    [Required]
    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    public AttendanceStatus Attending { get; set; }

    [Range(0, 20)]
    public int Seats { get; set; } = 1;

    [MaxLength(300)]
    public string? Note { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }
}
