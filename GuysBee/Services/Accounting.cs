using System.Globalization;
using System.Text;
using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Services;

/// <summary>Une ligne du suivi : commande en ligne payée (OrderId) ou saisie manuelle (EntryId).</summary>
public record LedgerRow(DateOnly Date, AccountingKind Kind, string Label, string Category, string? Party,
    PaymentMode PaymentMode, decimal Amount, int? EntryId, int? OrderId, string? ReceiptFile);

public static class Accounting
{
    public const string OnlineCategory = "Boutique en ligne";

    public static readonly (string Fr, string En)[] SaleCategories =
    [
        ("Marché", "Market"), ("Vente à la ferme", "Farm sale"), ("Revendeur", "Stockist"),
        ("Animation ou prestation", "Workshop or service"), ("Parrainage de ruches", "Hive sponsorship"), ("Autre vente", "Other sale")
    ];

    public static readonly (string Fr, string En)[] ExpenseCategories =
    [
        ("Pots, couvercles et emballages", "Jars, lids and packaging"), ("Étiquettes et impression", "Labels and printing"),
        ("Matériel apicole", "Beekeeping equipment"), ("Nourrissement", "Bee feed"), ("Santé des abeilles", "Bee health"),
        ("Cire, reines et essaims", "Wax, queens and swarms"), ("Carburant et déplacements", "Fuel and travel"),
        ("Emplacement de marché", "Market pitch"), ("Expédition des colis", "Parcel shipping"),
        ("Assurance et cotisations", "Insurance and memberships"), ("Frais bancaires et PayPal", "Bank and PayPal fees"),
        ("Autre dépense", "Other expense")
    ];

    public static readonly OrderStatus[] PaidStatuses =
        [OrderStatus.Paid, OrderStatus.Preparing, OrderStatus.Shipped, OrderStatus.Delivered];

    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    public static string Money(decimal value) => value.ToString("N2", French) + " €";

    public static (string Fr, string En)[] CategoriesFor(AccountingKind kind) =>
        kind == AccountingKind.Sale ? SaleCategories : ExpenseCategories;

    public static string CategoryLabel(string value) => SiteText.Pick(value, value == OnlineCategory
        ? "Online shop"
        : SaleCategories.Concat(ExpenseCategories).FirstOrDefault(c => c.Fr == value).En);

    public static string ModeLabel(PaymentMode mode) => SiteText.Pick(ModeFrench(mode), mode switch
    {
        PaymentMode.Cash => "Cash",
        PaymentMode.Cheque => "Cheque",
        PaymentMode.Card => "Card",
        PaymentMode.Transfer => "Bank transfer",
        PaymentMode.PayPal => "PayPal",
        _ => "Other"
    });

    public static string ModeFrench(PaymentMode mode) => mode switch
    {
        PaymentMode.Cash => "Espèces",
        PaymentMode.Cheque => "Chèque",
        PaymentMode.Card => "Carte bancaire",
        PaymentMode.Transfer => "Virement",
        PaymentMode.PayPal => "PayPal",
        _ => "Autre"
    };

    public static DateOnly LocalDate(DateTime utc)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone));
    }

    public static DateOnly Today => LocalDate(DateTime.UtcNow);

    public static async Task<List<LedgerRow>> LoadLedgerAsync(AppDbContext db)
    {
        var orders = await db.Orders.AsNoTracking()
            .Where(o => PaidStatuses.Contains(o.Status))
            .Select(o => new { o.Id, o.Number, o.CustomerName, o.Total, o.PaidUtc, o.CreatedUtc })
            .ToListAsync();
        var entries = await db.AccountingEntries.AsNoTracking().ToListAsync();

        return orders
            .Select(o => new LedgerRow(LocalDate(o.PaidUtc ?? o.CreatedUtc), AccountingKind.Sale, "Commande " + o.Number,
                OnlineCategory, o.CustomerName, PaymentMode.PayPal, o.Total, null, o.Id, null))
            .Concat(entries.Select(e => new LedgerRow(e.Date, e.Kind, e.Label, e.Category, e.Party, e.PaymentMode,
                e.Amount, e.Id, null, e.ReceiptFile)))
            .OrderByDescending(r => r.Date).ThenByDescending(r => r.OrderId ?? r.EntryId)
            .ToList();
    }

    /// <summary>Fichier CSV lisible directement par un tableur en français.</summary>
    public static byte[] ToCsv(IEnumerable<LedgerRow> rows)
    {
        var csv = new StringBuilder("Date;Type;Libellé;Catégorie;Client ou fournisseur;Paiement;Recette;Dépense;Justificatif\r\n");
        foreach (var r in rows.OrderBy(r => r.Date))
        {
            var amount = r.Amount.ToString("0.00", French);
            var sale = r.Kind == AccountingKind.Sale;
            csv.AppendJoin(';', r.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), sale ? "Recette" : "Dépense",
                    Cell(r.Label), Cell(r.Category), Cell(r.Party), ModeFrench(r.PaymentMode),
                    sale ? amount : "", sale ? "" : amount, r.ReceiptFile is null ? "" : "Oui")
                .Append("\r\n");
        }
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
    }

    // Évite qu'un tableur interprète une saisie comme une formule.
    private static string Cell(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if ("=+-@\t\r".Contains(value[0])) value = "'" + value;
        return value.IndexOfAny([';', '"', '\r', '\n']) < 0 ? value : "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}

/// <summary>Justificatifs (photos, PDF) : hors de wwwroot, lisibles uniquement depuis l'administration.</summary>
public class ReceiptStore
{
    public const long MaxBytes = 10 * 1024 * 1024;

    private readonly IWebHostEnvironment _env;
    public ReceiptStore(IWebHostEnvironment env) => _env = env;

    public string Folder => Path.Combine(_env.ContentRootPath, "App_Data", "justificatifs");

    /// <summary>Retourne le nom du fichier enregistré, ou null si le format ou la taille ne convient pas.</summary>
    public async Task<string?> SaveAsync(IFormFile file)
    {
        if (file.Length is 0 or > MaxBytes) return null;
        var head = new byte[12];
        await using var input = file.OpenReadStream();
        if (await input.ReadAtLeastAsync(head, head.Length, throwOnEndOfStream: false) < head.Length) return null;
        var extension = head switch
        {
            [0x25, 0x50, 0x44, 0x46, ..] => ".pdf",
            [0xFF, 0xD8, 0xFF, ..] => ".jpg",
            [0x89, 0x50, 0x4E, 0x47, ..] => ".png",
            [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50] => ".webp",
            _ => null
        };
        if (extension is null) return null;

        Directory.CreateDirectory(Folder);
        var name = Guid.NewGuid().ToString("N") + extension;
        await using var output = File.Create(Path.Combine(Folder, name));
        input.Position = 0;
        await input.CopyToAsync(output);
        return name;
    }

    public (string Path, string ContentType)? Find(string? name)
    {
        if (string.IsNullOrEmpty(name) || name != System.IO.Path.GetFileName(name)) return null;
        var path = System.IO.Path.Combine(Folder, name);
        if (!File.Exists(path)) return null;
        return (path, System.IO.Path.GetExtension(name) switch
        {
            ".pdf" => "application/pdf",
            ".jpg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        });
    }

    public void Delete(string? name)
    {
        if (Find(name) is { } file) File.Delete(file.Path);
    }
}
