using System.Text;

namespace WedInvite.Web.Services;

public static class CsvWriter
{
    // The UTF-8 BOM is load-bearing: without it Excel on a Vietnamese Windows
    // machine reads the file as the system codepage and mangles every name.
    public static byte[] Write(IEnumerable<string> header, IEnumerable<IEnumerable<string>> rows)
    {
        var builder = new StringBuilder();
        AppendRow(builder, header);

        foreach (var row in rows)
        {
            AppendRow(builder, row);
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var body = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)
            .GetBytes(builder.ToString());

        var buffer = new byte[preamble.Length + body.Length];
        preamble.CopyTo(buffer, 0);
        body.CopyTo(buffer, preamble.Length);

        return buffer;
    }

    private static void AppendRow(StringBuilder builder, IEnumerable<string> cells) =>
        builder.Append(string.Join(',', cells.Select(Escape))).Append("\r\n");

    private static string Escape(string value) =>
        value.AsSpan().IndexOfAny(",\"\r\n") >= 0
            ? $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\""
            : value;
}
