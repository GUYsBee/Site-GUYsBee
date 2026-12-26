using System.Globalization;

namespace GuysBee.Areas.Admin.Pages;

/// <summary>Lecture tolérante des nombres saisis dans le back-office.</summary>
public static class AdminInput
{
    /// <summary>Accepte « 9,10 », « 9.10 » ou « 9,10 € » quelle que soit la langue affichée.</summary>
    public static bool TryPrice(string? text, out decimal price) =>
        decimal.TryParse(text?.Replace("€", "").Replace(',', '.').Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out price);

    public static bool TryCount(string? text, out int count) =>
        int.TryParse(text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out count);
}
