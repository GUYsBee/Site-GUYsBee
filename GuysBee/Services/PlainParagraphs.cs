using System.Net;
using System.Text.RegularExpressions;

namespace GuysBee.Services;

/// <summary>Un texte fait de simples paragraphes peut être corrigé sans éditeur ; une mise en forme plus riche, non.</summary>
public static partial class PlainParagraphs
{
    public static string? Read(string? html)
    {
        var lines = Breaks().Split(html ?? "")
            .Select(part => part.Trim())
            .Where(part => part.Length > 0)
            .ToList();
        return lines.Any(line => line.Contains('<'))
            ? null
            : string.Join('\n', lines.Select(WebUtility.HtmlDecode));
    }

    public static string Write(string text) => string.Concat(text.Split('\n')
        .Select(line => line.Trim())
        .Where(line => line.Length > 0)
        .Select(line => $"<p>{line.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")}</p>"));

    [GeneratedRegex(@"</?p>|<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex Breaks();
}
