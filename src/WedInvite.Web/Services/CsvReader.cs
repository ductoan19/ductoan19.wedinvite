using System.Text;

namespace WedInvite.Web.Services;

public static class CsvReader
{
    private static readonly char[] Delimiters = [',', ';', '\t'];

    /// <summary>Excel on a Vietnamese Windows writes ';' as the list separator,
    /// so the delimiter is detected from the header rather than assumed.</summary>
    public static List<string[]> Read(string content)
    {
        var rows = new List<string[]>();
        if (string.IsNullOrWhiteSpace(content))
        {
            return rows;
        }

        var delimiter = DetectDelimiter(content);
        var field = new StringBuilder();
        var row = new List<string>();
        var quoted = false;

        for (var i = 0; i < content.Length; i++)
        {
            var c = content[i];

            if (quoted)
            {
                if (c != '"')
                {
                    field.Append(c);
                }
                else if (i + 1 < content.Length && content[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else
                {
                    quoted = false;
                }

                continue;
            }

            if (c == '"' && field.Length == 0)
            {
                quoted = true;
            }
            else if (c == delimiter)
            {
                row.Add(field.ToString().Trim());
                field.Clear();
            }
            else if (c is '\r')
            {
                // handled by the \n branch
            }
            else if (c == '\n')
            {
                row.Add(field.ToString().Trim());
                field.Clear();
                AddRow(rows, row);
                row.Clear();
            }
            else
            {
                field.Append(c);
            }
        }

        row.Add(field.ToString().Trim());
        AddRow(rows, row);

        return rows;
    }

    /// <summary>Excel writes CSV in the system codepage unless "CSV UTF-8" is
    /// chosen, which mangles Vietnamese. Strict decoding turns that into a clear
    /// error instead of silently importing corrupted names.</summary>
    public static bool TryDecodeUtf8(byte[] bytes, out string content)
    {
        try
        {
            content = new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(StripBom(bytes));
            return true;
        }
        catch (DecoderFallbackException)
        {
            content = string.Empty;
            return false;
        }
    }

    private static byte[] StripBom(byte[] bytes) =>
        bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF
            ? bytes[3..]
            : bytes;

    private static char DetectDelimiter(string content)
    {
        var firstLine = content.Split('\n')[0];

        return Delimiters
            .OrderByDescending(d => firstLine.Count(c => c == d))
            .First();
    }

    private static void AddRow(List<string[]> rows, List<string> row)
    {
        if (row.Any(static cell => !string.IsNullOrWhiteSpace(cell)))
        {
            rows.Add([.. row]);
        }
    }
}
