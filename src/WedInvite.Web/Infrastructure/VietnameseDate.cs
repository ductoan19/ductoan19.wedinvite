using System.Globalization;

namespace WedInvite.Web.Infrastructure;

public static class VietnameseDate
{
    public static readonly TimeSpan IndochinaTime = TimeSpan.FromHours(7);

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("vi-VN");

    public static DateTimeOffset Local(DateTimeOffset value) => value.ToOffset(IndochinaTime);

    public static string DayOfWeek(DateTimeOffset value) =>
        Culture.TextInfo.ToTitleCase(Local(value).ToString("dddd", Culture));

    public static string Time(DateTimeOffset value) =>
        Local(value).ToString(@"HH\hmm", CultureInfo.InvariantCulture);

    public static string DayAndMonth(DateTimeOffset value) =>
        Local(value).ToString("dd/MM", CultureInfo.InvariantCulture);

    public static string FullDate(DateTimeOffset value) =>
        Local(value).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    public static string Iso(DateTimeOffset value) =>
        value.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture);
}
