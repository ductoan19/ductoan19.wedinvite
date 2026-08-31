using System.ComponentModel.DataAnnotations;

namespace WedInvite.Web.Models;

public sealed class RsvpForm
{
    [Required(ErrorMessage = "Bạn vui lòng cho biết tên nhé.")]
    [MaxLength(120, ErrorMessage = "Tên hơi dài quá.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Bạn chọn giúp một phương án nhé.")]
    public AttendanceStatus? Attending { get; set; }

    [Range(0, 20, ErrorMessage = "Số người đi cùng không hợp lệ.")]
    public int Seats { get; set; } = 1;

    [MaxLength(300, ErrorMessage = "Ghi chú hơi dài quá.")]
    public string? Note { get; set; }

    // Honeypot: hidden from humans by the .hp rule, so any value means a bot.
    [StringLength(0)]
    public string? Website { get; set; }
}

public sealed class WishForm
{
    [Required(ErrorMessage = "Bạn vui lòng cho biết tên nhé.")]
    [MaxLength(120, ErrorMessage = "Tên hơi dài quá.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Bạn viết vài dòng cho tụi mình nha.")]
    [MaxLength(500, ErrorMessage = "Lời chúc dài quá, bạn rút gọn giúp nhé.")]
    public string Message { get; set; } = string.Empty;

    [StringLength(0)]
    public string? Website { get; set; }
}
