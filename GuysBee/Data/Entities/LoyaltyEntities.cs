namespace GuysBee.Data.Entities;

/// <summary>Ce que mesure le montant d'un palier : l'ensemble des commandes du client, ou la seule commande en cours.</summary>
public enum LoyaltyScope { AllOrders = 0, SingleOrder = 1 }

/// <summary>Palier de fidélité : un cadeau offert au client connecté qui atteint un montant d'achats.</summary>
public class LoyaltyGift
{
    public int Id { get; set; }
    public LoyaltyScope Scope { get; set; }
    /// <summary>Montant minimum de produits selon <see cref="Scope"/> (hors livraison, animations et parrainages).</summary>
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
