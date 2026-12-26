using System.Globalization;
using System.Text.RegularExpressions;
using GuysBee.Data.Entities;

namespace GuysBee.Services;

public record MarketOccurrence(MarketEvent Market, DateTime Date);

/// <summary>Prochains rendez-vous sur les marchés, calculés à partir des jours de la semaine.</summary>
public static partial class MarketSchedule
{
    [GeneratedRegex(@"(\d{1,2})\s*[h:]\s*(\d{2})?", RegexOptions.IgnoreCase)]
    private static partial Regex Time();

    /// <summary>Le premier passage de chaque marché dans les sept prochains jours, du plus proche au plus lointain.</summary>
    public static List<MarketOccurrence> Upcoming(IEnumerable<MarketEvent> markets, DateTime now) =>
        markets.Select(m => Next(m, now)).OfType<MarketOccurrence>()
            .OrderBy(o => o.Date).ThenBy(o => Times(o.Market.Hours).Start ?? TimeSpan.Zero).ThenBy(o => o.Market.Title)
            .ToList();

    private static MarketOccurrence? Next(MarketEvent market, DateTime now)
    {
        for (var offset = 0; offset <= 7; offset++)
        {
            var date = now.Date.AddDays(offset);
            var index = ((int)date.DayOfWeek + 6) % 7;
            if (!WeekDays.Has(market.DaysMask, index)) continue;
            // Un marché déjà terminé aujourd'hui n'est plus annoncé.
            if (offset == 0 && Times(market.Hours).End is { } end && now.TimeOfDay >= end) continue;
            return new MarketOccurrence(market, date);
        }
        return null;
    }

    private static (TimeSpan? Start, TimeSpan? End) Times(string? hours)
    {
        var found = Time().Matches(hours ?? "")
            .Select(m => (Hour: int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
                          Minute: m.Groups[2].Success ? int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) : 0))
            .Where(t => t.Hour <= 24 && t.Minute < 60)
            .Select(t => new TimeSpan(t.Hour, t.Minute, 0))
            .ToList();
        return found.Count < 2 ? (found.Count == 1 ? found[0] : null, null) : (found[0], found[^1]);
    }

    public static string DayLabel(DateTime date, DateTime now)
    {
        if (date.Date == now.Date) return SiteText.Pick("Aujourd’hui", "Today");
        if (date.Date == now.Date.AddDays(1)) return SiteText.Pick("Demain", "Tomorrow");
        var culture = CultureInfo.GetCultureInfo(SiteText.IsEnglish ? "en-GB" : "fr-FR");
        var name = date.ToString("dddd", culture);
        return culture.TextInfo.ToUpper(name[0]) + name[1..];
    }
}
