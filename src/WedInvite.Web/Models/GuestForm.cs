using System.ComponentModel.DataAnnotations;

namespace WedInvite.Web.Models;

public sealed class GuestForm
{
    public int? Id { get; set; }

    // Must satisfy SlugRouteConstraint, otherwise the guest's own link would not
    // route. Left blank, SlugGenerator produces one.
    [MaxLength(32, ErrorMessage = "Mã mời tối đa 32 ký tự.")]
    [RegularExpression(
        @"^[a-z0-9]([a-z0-9-]*[a-z0-9])?$",
        ErrorMessage = "Mã mời chỉ gồm chữ thường a-z, số và dấu gạch ngang.")]
    public string? Slug { get; set; }

    [MaxLength(40, ErrorMessage = "Cách gọi hơi dài.")]
    public string? Salutation { get; set; }

    [MaxLength(120, ErrorMessage = "Tên phụ hơi dài.")]
    public string? DisplayName2 { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên khách.")]
    [MaxLength(120, ErrorMessage = "Tên hơi dài.")]
    public string DisplayName { get; set; } = string.Empty;

    [DataType(DataType.DateTime)]
    public DateTime? InvitedAt { get; set; }

    public VenueSide InvitedVenue { get; set; } = VenueSide.Groom;

    [Range(0, 20, ErrorMessage = "Số chỗ phải từ 0 đến 20.")]
    public int InvitedSeats { get; set; } = 1;

    [MaxLength(500, ErrorMessage = "Lời nhắn riêng hơi dài.")]
    public string? PersonalMessage { get; set; }

    [MaxLength(500, ErrorMessage = "Lời nhắn phụ hơi dài.")]
    public string? PersonalMessage2 { get; set; }

    public bool IsNew => Id is null;

    public static GuestForm FromGuest(Guest guest) => new()
    {
        Id = guest.Id,
        Slug = guest.Slug,
        Salutation = guest.Salutation,
        DisplayName2 = guest.DisplayName2,
        DisplayName = guest.DisplayName,
        InvitedAt = guest.InvitedAt is null
            ? null
            : Infrastructure.VietnameseDate.Local(guest.InvitedAt.Value).DateTime,
        InvitedVenue = guest.InvitedVenue,
        InvitedSeats = guest.InvitedSeats,
        PersonalMessage = guest.PersonalMessage,
        PersonalMessage2 = guest.PersonalMessage2,
    };
}
