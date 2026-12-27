namespace GuysBee.Data.Entities;

/// <summary>Palier de fidélité : un cadeau offert au client connecté dont le panier atteint un montant.</summary>
public class LoyaltyGift
{
    public int Id { get; set; }
    /// <summary>Montant minimum des produits du panier (hors livraison, animations et parrainages).</summary>
    public decimal MinAmount { get; set; }
    /// <summary>Nombre de commandes déjà payées exigé (0 = dès la première).</summary>
    public int MinPreviousOrders { get; set; }
    /// <summary>Produit de la boutique offert ; nul pour un cadeau personnalisé.</summary>
    public int? ProductVariantId { get; set; }
    public ProductVariant? ProductVariant { get; set; }
    /// <summary>Nom du cadeau personnalisé (inutilisé pour un produit de la boutique).</summary>
    public string Name { get; set; } = "";
    public string? NameEn { get; set; }
    public int? MediaId { get; set; }
    public MediaAsset? Media { get; set; }
    public bool IsActive { get; set; } = true;
}
