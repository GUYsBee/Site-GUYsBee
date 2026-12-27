using System.Globalization;
using System.Text;

namespace GuysBee.Services;

/// <summary>Lecture d'une liste d'anciennes factures enregistrée en CSV depuis un tableur.</summary>
public static class InvoiceCsv
{
    public const int MaxRows = 1000;
    public const string Template = "Numéro;Date;Client;Montant;Adresse\r\nF-2025-001;15/03/2025;Épicerie du village;125,50;2 place de l'Église 69690 Bessenay\r\n";

    private static readonly string[] DateFormats = ["d/M/yyyy", "d-M-yyyy", "d.M.yyyy", "yyyy-MM-dd"];

    /// <summary>Retourne les factures lues ; en cas d'erreur, la liste des problèmes ligne par ligne.</summary>
    public static (List<ImportedInvoice> Rows, List<string> Errors) Read(byte[] content)
    {
        var rows = new List<ImportedInvoice>();
        var errors = new List<string>();
        var records = Split(Decode(content));
        if (records.Count == 0)
            return (rows, [SiteText.Pick("Le fichier est vide.", "The file is empty.")]);

        var header = records[0].Select(Normalize).ToList();
        int Column(params string[] names) => header.FindIndex(h => names.Contains(h));
        var number = Column("numero", "n°", "facture", "numero de facture", "number");
        var date = Column("date", "date de facture");
        var customer = Column("client", "nom", "customer");
        var amount = Column("montant", "total", "montant ttc", "total ttc", "amount");
        var address = Column("adresse", "address");
        if (number < 0 || date < 0 || customer < 0 || amount < 0)
            return (rows, [SiteText.Pick("La première ligne doit contenir les titres Numéro, Date, Client et Montant.", "The first row must contain the headings Numéro, Date, Client and Montant.")]);
        if (records.Count - 1 > MaxRows)
            return (rows, [SiteText.Pick($"Importez {MaxRows} factures au maximum à la fois.", $"Import at most {MaxRows} invoices at a time.")]);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 1; i < records.Count; i++)
        {
            var record = records[i];
            string Value(int column) => column >= 0 && column < record.Count ? record[column].Trim() : "";
            if (record.All(string.IsNullOrWhiteSpace)) continue;

            var problems = new List<string>();
            if (Value(number).Length == 0) problems.Add(SiteText.Pick("numéro manquant", "missing number"));
            else if (!seen.Add(Value(number))) problems.Add(SiteText.Pick("numéro en double dans le fichier", "number repeated in the file"));
            if (!TryDate(Value(date), out var day)) problems.Add(SiteText.Pick("date non reconnue (ex. 15/03/2025)", "unrecognised date (e.g. 15/03/2025)"));
            if (Value(customer).Length == 0) problems.Add(SiteText.Pick("client manquant", "missing customer"));
            if (!TryAmount(Value(amount), out var total)) problems.Add(SiteText.Pick("montant non reconnu (ex. 125,50)", "unrecognised amount (e.g. 125.50)"));

            if (problems.Count > 0)
                errors.Add(SiteText.Pick($"Ligne {i + 1} : ", $"Row {i + 1}: ") + string.Join(", ", problems) + ".");
            else
                rows.Add(new ImportedInvoice(Value(number), day, Value(customer), total, Value(address)));
        }
        if (rows.Count == 0 && errors.Count == 0)
            errors.Add(SiteText.Pick("Aucune facture dans ce fichier.", "No invoices in this file."));
        return (rows, errors);
    }

    public static bool TryDate(string? text, out DateOnly date) =>
        DateOnly.TryParseExact(text?.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
        && date.Year is >= 2000 and <= 2100;

    /// <summary>Accepte « 1 234,50 € », « 1.234,50 » ou « 1,234.50 ».</summary>
    public static bool TryAmount(string? text, out decimal amount)
    {
        var clean = string.Concat((text ?? "").Where(c => !char.IsWhiteSpace(c) && c != '€'));
        var comma = clean.LastIndexOf(',');
        var dot = clean.LastIndexOf('.');
        if (comma >= 0 && dot >= 0) clean = clean.Replace(comma > dot ? "." : ",", "");
        var ok = decimal.TryParse(clean.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount);
        amount = Math.Round(amount, 2);
        return ok && amount > 0;
    }

    // Excel en français enregistre souvent en Windows-1252 plutôt qu'en UTF-8.
    private static string Decode(byte[] content)
    {
        try
        {
            return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(content).TrimStart('\uFEFF');
        }
        catch (DecoderFallbackException)
        {
            return CodePagesEncodingProvider.Instance.GetEncoding(1252)!.GetString(content);
        }
    }

    private static string Normalize(string value) =>
        string.Concat(value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));

    private static List<List<string>> Split(string text)
    {
        var records = new List<List<string>>();
        var firstLine = text.Split('\n', 2)[0];
        var separator = firstLine.Contains(';') ? ';' : firstLine.Contains('\t') ? '\t' : ',';
        var record = new List<string>();
        var field = new StringBuilder();
        var quoted = false;

        void EndRecord()
        {
            record.Add(field.ToString());
            field.Clear();
            if (record.Count > 1 || record[0].Length > 0) records.Add(record);
            record = new List<string>();
        }

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c != '"') field.Append(c);
                else if (i + 1 < text.Length && text[i + 1] == '"') field.Append(text[++i]);
                else quoted = false;
            }
            else if (c == '"' && field.Length == 0) quoted = true;
            else if (c == separator)
            {
                record.Add(field.ToString());
                field.Clear();
            }
            else if (c == '\n') EndRecord();
            else if (c != '\r') field.Append(c);
        }
        if (field.Length > 0 || record.Count > 0) EndRecord();
        return records;
    }
}
