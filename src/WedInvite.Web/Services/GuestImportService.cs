using System.Globalization;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WedInvite.Web.Data;
using WedInvite.Web.Infrastructure;
using WedInvite.Web.Models;
using WedInvite.Web.Options;

namespace WedInvite.Web.Services;

public sealed class GuestImportService(
    WeddingDbContext db,
    IOptions<WeddingOptions> wedding,
    TimeProvider clock) : IGuestImportService
{
    private const string SlugColumn = "slug";
    private const string SheetGuests = "Guests";
    private const string SheetLookup = "Lookup";

    private static readonly string[] Headers =
        ["slug", "salutation", "name", "name2", "venue", "invited_at", "seats", "message", "message2"];

    private static readonly string[] InvitedAtFormats =
    [
        "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-ddTHH:mm:ss", "dd/MM/yyyy HH:mm", "d/M/yyyy H:mm",
    ];

    private readonly WeddingOptions _wedding = wedding.Value;

    public async Task<GuestImportResult> ImportAsync(byte[] csv, CancellationToken ct = default)
    {
        var result = new GuestImportResult();

        if (!CsvReader.TryDecodeUtf8(csv, out var content))
        {
            result.FatalError =
                "File không phải UTF-8. Khi lưu từ Excel, hãy chọn định dạng “CSV UTF-8 (Comma delimited)”.";
            return result;
        }

        var rows = CsvReader.Read(content);
        if (rows.Count < 2)
        {
            result.FatalError = "File không có dòng dữ liệu nào (chỉ có tiêu đề hoặc rỗng).";
            return result;
        }

        var columns = MapHeader(rows[0]);
        if (!columns.ContainsKey("name"))
        {
            result.FatalError =
                $"Thiếu cột “name”. Tiêu đề cần có: {string.Join(", ", Headers)}.";
            return result;
        }

        // Loaded once: 300 guests is a trivial set, and this keeps the loop from
        // issuing a query per row.
        var bySlug = await db.Guests.ToDictionaryAsync(g => g.Slug, StringComparer.Ordinal, ct);
        var seen = new HashSet<string>(StringComparer.Ordinal);

        // Slug and Slug2 share one URL space, so a new code must avoid both.
        var taken = new HashSet<string>(
            bySlug.Keys.Concat(bySlug.Values.Select(static g => g.Slug2)), StringComparer.Ordinal);

        for (var i = 1; i < rows.Count; i++)
        {
            var row = new GuestImportRow
            {
                LineNumber = i + 1,
                Name = Value(rows[i], columns, "name"),
            };
            result.Rows.Add(row);

            try
            {
                ApplyRow(rows[i], columns, row, bySlug, seen, taken);
            }
            catch (Exception ex) when (ex is FormatException or InvalidOperationException)
            {
                row.Outcome = GuestImportOutcome.Failed;
                row.Error = ex.Message;
            }
        }

        if (result.Rows.Any(static r => r.Outcome != GuestImportOutcome.Failed))
        {
            await db.SaveChangesAsync(ct);
        }

        return result;
    }

    private void ApplyRow(
        string[] cells,
        Dictionary<string, int> columns,
        GuestImportRow row,
        Dictionary<string, Guest> bySlug,
        HashSet<string> seen,
        HashSet<string> taken)
    {
        // Everything is parsed and validated before the DbContext is touched.
        // Adding the entity first meant a row that failed a later check was still
        // reported as an error yet persisted with partial values.
        var name = Value(cells, columns, "name");
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new FormatException("Thiếu tên khách.");
        }

        var slug = Value(cells, columns, SlugColumn).Trim().ToLowerInvariant();
        if (slug.Length > 0 && !SlugRouteConstraint.IsValid(slug))
        {
            throw new FormatException(
                $"Mã mời “{slug}” không hợp lệ — chỉ chữ thường a-z, số và dấu gạch ngang.");
        }

        if (slug.Length > 0 && !seen.Add(slug))
        {
            throw new InvalidOperationException($"Mã mời “{slug}” bị trùng trong file.");
        }

        if (slug.Length > 0 && !bySlug.ContainsKey(slug) && taken.Contains(slug))
        {
            throw new InvalidOperationException($"Mã mời “{slug}” đã được dùng làm link phụ của khách khác.");
        }

        var salutation = Nullable(Value(cells, columns, "salutation"));
        var name2 = Nullable(Value(cells, columns, "name2"));
        var message = Nullable(Value(cells, columns, "message"));
        var message2 = Nullable(Value(cells, columns, "message2"));
        var venue = ParseVenue(Value(cells, columns, "venue"));
        var invitedAt = ParseInvitedAt(Value(cells, columns, "invited_at"));
        var seats = ParseSeats(Value(cells, columns, "seats"));

        Guest guest;
        if (slug.Length > 0 && bySlug.TryGetValue(slug, out var existing))
        {
            guest = existing;
            row.Outcome = GuestImportOutcome.Updated;
        }
        else
        {
            if (slug.Length > 0)
            {
                taken.Add(slug);
            }

            guest = new Guest
            {
                Slug = slug.Length > 0 ? slug : NewSlug(taken),
                Slug2 = NewSlug(taken),
                CreatedAt = clock.GetUtcNow(),
            };
            db.Guests.Add(guest);
            bySlug[guest.Slug] = guest;
            row.Outcome = GuestImportOutcome.Created;
        }

        row.Slug = guest.Slug;

        guest.DisplayName = name.Trim();
        guest.DisplayName2 = name2;
        guest.Salutation = salutation;
        guest.PersonalMessage = message;
        guest.PersonalMessage2 = message2;
        guest.InvitedVenue = venue;
        guest.InvitedAt = invitedAt;
        guest.InvitedSeats = seats;
    }

    /// <summary>Reserves the code in <paramref name="taken"/> as it returns it.</summary>
    private static string NewSlug(HashSet<string> taken)
    {
        for (var attempt = 0; attempt < 8; attempt++)
        {
            var slug = SlugGenerator.Create();
            if (taken.Add(slug))
            {
                return slug;
            }
        }

        throw new InvalidOperationException("Không sinh được mã mời duy nhất.");
    }

    private static VenueSide ParseVenue(string raw)
    {
        var value = raw.Trim();

        if (value.Length == 0 || value.Equals("Groom", StringComparison.OrdinalIgnoreCase))
        {
            return VenueSide.Groom;
        }

        if (value.Equals("Bride", StringComparison.OrdinalIgnoreCase))
        {
            return VenueSide.Bride;
        }

        // Accept the Vietnamese labels the template offers.
        if (value.Contains("gái", StringComparison.OrdinalIgnoreCase)
            || value.Contains("gai", StringComparison.OrdinalIgnoreCase))
        {
            return VenueSide.Bride;
        }

        if (value.Contains("trai", StringComparison.OrdinalIgnoreCase))
        {
            return VenueSide.Groom;
        }

        throw new FormatException($"Nơi mời “{raw}” không hợp lệ — dùng Groom/Bride hoặc Nhà Trai/Nhà Gái.");
    }

    private static DateTimeOffset? ParseInvitedAt(string raw)
    {
        var value = raw.Trim();
        if (value.Length == 0)
        {
            return null;
        }

        if (!DateTime.TryParseExact(
                value, InvitedAtFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsed)
            && !DateTime.TryParse(
                value, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
        {
            throw new FormatException($"Giờ mời “{raw}” không đọc được — dùng dạng 2026-11-21 16:00.");
        }

        return new DateTimeOffset(parsed, VietnameseDate.IndochinaTime);
    }

    private static int? ParseSeats(string raw)
    {
        var value = raw.Trim();
        if (value.Length == 0)
        {
            return null;
        }

        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seats)
            || seats is < 0 or > 20)
        {
            throw new FormatException($"Số chỗ “{raw}” không hợp lệ — nhập số từ 0 đến 20.");
        }

        return seats;
    }

    private static Dictionary<string, int> MapHeader(string[] header)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < header.Length; i++)
        {
            var key = header[i].Trim().Replace(" ", "_", StringComparison.Ordinal).ToLowerInvariant();
            map.TryAdd(key, i);
        }

        return map;
    }

    private static string Value(string[] cells, Dictionary<string, int> columns, string column) =>
        columns.TryGetValue(column, out var index) && index < cells.Length ? cells[index] : string.Empty;

    private static string? Nullable(string value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public byte[] BuildTemplate()
    {
        using var workbook = new XLWorkbook();
        var lookup = BuildLookupSheet(workbook);
        BuildGuestsSheet(workbook, lookup);

        workbook.Worksheets.Worksheet(SheetGuests).SetTabActive();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return stream.ToArray();
    }

    private IXLWorksheet BuildLookupSheet(XLWorkbook workbook)
    {
        var sheet = workbook.AddWorksheet(SheetLookup);

        sheet.Cell("A1").Value = "invited_at";
        sheet.Cell("B1").Value = "Giờ mời (tham khảo)";
        sheet.Cell("D1").Value = "salutation";
        sheet.Cell("F1").Value = "venue";
        sheet.Cell("G1").Value = "Nơi mời (tham khảo)";
        sheet.Range("A1:G1").Style.Font.SetBold();

        var slots = _wedding.InviteSlotTimes.ToList();
        for (var i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            sheet.Cell(i + 2, 1).SetValue(slot.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            sheet.Cell(i + 2, 2).SetValue(
                $"{VietnameseDate.DayOfWeek(new DateTimeOffset(slot, VietnameseDate.IndochinaTime))} "
                + $"{slot:dd/MM} · {slot.ToString(@"HH\hmm", CultureInfo.InvariantCulture)}");
        }

        var salutations = _wedding.Salutations.ToList();
        for (var i = 0; i < salutations.Count; i++)
        {
            sheet.Cell(i + 2, 4).SetValue(salutations[i]);
        }

        sheet.Cell("F2").SetValue("Groom");
        sheet.Cell("G2").SetValue("Nhà Trai");
        sheet.Cell("F3").SetValue("Bride");
        sheet.Cell("G3").SetValue("Nhà Gái");

        sheet.Columns().AdjustToContents();

        return sheet;
    }

    private void BuildGuestsSheet(XLWorkbook workbook, IXLWorksheet lookup)
    {
        var sheet = workbook.AddWorksheet(SheetGuests);
        const int LastRow = 320;

        for (var i = 0; i < Headers.Length; i++)
        {
            sheet.Cell(1, i + 1).SetValue(Headers[i]);
        }

        var header = sheet.Range(1, 1, 1, Headers.Length);
        header.Style.Font.SetBold();
        header.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#1F3A2E"));
        header.Style.Font.SetFontColor(XLColor.White);
        sheet.SheetView.FreezeRows(1);

        var slotCount = Math.Max(1, _wedding.InviteSlotTimes.Count());
        var salutationCount = Math.Max(1, _wedding.Salutations.Count);

        // Dropdowns sourced from the Lookup sheet. Excel shows these as a
        // picker, which is what keeps invited_at values parseable on import.
        Dropdown(sheet.Range(2, 2, LastRow, 2), lookup.Range(2, 4, salutationCount + 1, 4));
        Dropdown(sheet.Range(2, 5, LastRow, 5), lookup.Range(2, 6, 3, 6));
        Dropdown(sheet.Range(2, 6, LastRow, 6), lookup.Range(2, 1, slotCount + 1, 1));

        var seats = sheet.Range(2, 7, LastRow, 7).CreateDataValidation();
        seats.WholeNumber.Between(0, 20);
        seats.ErrorTitle = "Số chỗ";
        seats.ErrorMessage = "Nhập số nguyên từ 0 đến 20.";

        sheet.Column(1).Width = 18;
        sheet.Column(2).Width = 12;
        sheet.Column(3).Width = 26;
        sheet.Column(4).Width = 26;
        sheet.Column(5).Width = 10;
        sheet.Column(6).Width = 18;
        sheet.Column(7).Width = 8;
        sheet.Column(8).Width = 42;
        sheet.Column(9).Width = 42;
        sheet.Range(2, 1, LastRow, 9).Style.Alignment.SetWrapText(false);
        sheet.Column(6).Style.NumberFormat.SetFormat("@");

        AddInstructions(sheet);
    }

    // The IXLRange overload of List() silently produced no validation element in
    // ClosedXML 0.105; the explicit cross-sheet formula string does work.
    private static void Dropdown(IXLRange target, IXLRange source)
    {
        var address = source.RangeAddress.ToStringFixed(XLReferenceStyle.A1, includeSheet: true);

        var validation = target.CreateDataValidation();
        validation.List($"={address}", inCellDropdown: true);
        validation.IgnoreBlanks = true;
        validation.ErrorStyle = XLErrorStyle.Warning;
    }

    private static void AddInstructions(IXLWorksheet sheet)
    {
        var notes = sheet.Cell("K1");
        notes.SetValue("Hướng dẫn");
        notes.Style.Font.SetBold();

        var lines = new[]
        {
            "• slug = mã mời. Để trống -> hệ thống tự sinh. Có sẵn -> cập nhật khách đó.",
            "• name là bắt buộc và hiện ở trang bìa. name2 hiện ở trang trong.",
            "• message hiện ở trang bìa, message2 hiện ở trang trong.",
            "• Để trống name2 / message2 thì trang trong dùng lại name / message.",
            "• salutation / venue / invited_at chọn từ danh sách.",
            "• invited_at để trống nếu chưa xếp suất.",
            "• seats: 0-20. message: lời nhắn riêng, có thể để trống.",
            "• Lưu lại bằng: File > Save As > CSV UTF-8 (Comma delimited).",
            "• Không đổi tên các cột ở dòng 1.",
        };

        for (var i = 0; i < lines.Length; i++)
        {
            sheet.Cell(i + 2, 11).SetValue(lines[i]);
        }

        sheet.Column(11).Width = 78;
    }
}
