using System.ComponentModel.DataAnnotations;

namespace WedInvite.Web.Models;

public sealed class Wish
{
    public int Id { get; set; }

    public int? GuestId { get; set; }

    public Guest? Guest { get; set; }

    [Required]
    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Message { get; set; } = string.Empty;

    public bool IsHidden { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
