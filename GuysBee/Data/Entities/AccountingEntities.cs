namespace GuysBee.Data.Entities;

public enum AccountingKind { Sale = 0, Expense = 1 }

public enum PaymentMode { Cash = 0, Cheque = 1, Card = 2, Transfer = 3, PayPal = 4, Other = 5 }

/// <summary>Vente hors site ou dépense saisie à la main. Les commandes en ligne ne sont pas recopiées ici.</summary>
public class AccountingEntry
{
    public int Id { get; set; }
    public AccountingKind Kind { get; set; }
    public DateOnly Date { get; set; }
    public string Label { get; set; } = "";
    public string Category { get; set; } = "";
    /// <summary>Client ou fournisseur.</summary>
    public string? Party { get; set; }
    public PaymentMode PaymentMode { get; set; }
    public decimal Amount { get; set; }
    /// <summary>Nom du fichier justificatif, conservé hors de wwwroot.</summary>
    public string? ReceiptFile { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Facture ou avoir : non modifiable, les coordonnées sont figées à l'émission.</summary>
public class Invoice
{
    public int Id { get; set; }
    public int Year { get; set; }
    public int Sequence { get; set; }
    public string Number { get; set; } = "";
    public DateOnly IssuedOn { get; set; }
    public DateOnly SaleDate { get; set; }
    public string CustomerName { get; set; } = "";
    public string CustomerAddress { get; set; } = "";
    public string? CustomerEmail { get; set; }
    public int? OrderId { get; set; }
    public int? AccountingEntryId { get; set; }
    /// <summary>Renseigné sur un avoir : facture annulée.</summary>
    public int? CreditedInvoiceId { get; set; }
    public string? CreditedNumber { get; set; }
    public decimal Total { get; set; }
    public bool VatExempt { get; set; }
    public decimal VatRate { get; set; }
    public string SellerName { get; set; } = "";
    public string SellerAddress { get; set; } = "";
    public string? SellerContact { get; set; }
    public string SellerSiret { get; set; } = "";
    public string? SellerVatNumber { get; set; }
    public string? PaymentTerms { get; set; }
    public string? FooterNote { get; set; }
    /// <summary>Ancienne facture reprise d'ailleurs : elle n'est pas remise en page par le site.</summary>
    public bool IsImported { get; set; }
    /// <summary>Document importé (PDF ou photo), rangé avec les justificatifs.</summary>
    public string? FileName { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public List<InvoiceLine> Lines { get; set; } = new();
}

public class InvoiceLine
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public string Label { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
