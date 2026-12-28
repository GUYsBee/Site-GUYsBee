namespace GuysBee.Areas.Admin.Pages;

/// <summary>Page publique montrée dans le panneau d'aperçu, pour chaque écran de l'administration.</summary>
public static class SitePreview
{
    private static readonly Dictionary<string, string> Pages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/Index"] = "/",
        ["/Actualites/Index"] = "/Actualites",
        ["/Animations/Index"] = "/Animations",
        ["/Annonce/Index"] = "/",
        ["/Avis/Index"] = "/",
        ["/Boutique/Index"] = "/Produits",
        ["/Calendrier/Index"] = "/Calendrier",
        ["/Clients/Index"] = "/Compte/Connexion",
        ["/Clients/Inscriptions"] = "/Compte/Inscription",
        ["/Equipe/Index"] = "/p/histoire?gbApercu=1",
        ["/Faq/Index"] = "/Faq",
        ["/Fidelite/Index"] = "/Fidelite?gbApercu=1",
        ["/Marches/Index"] = "/OuNousTrouver",
        ["/Miels/Index"] = "/Produits",
        ["/Miels/Gammes"] = "/Produits",
        ["/Miels/Nouveau"] = "/Produits",
        ["/MisesEnAvant/Index"] = "/",
        ["/Navigation/Index"] = "/",
        ["/Newsletter/Index"] = "/Newsletter",
        ["/OuNousTrouver/Index"] = "/OuNousTrouver",
        ["/Parrainage/Index"] = "/Parrainage",
        ["/Photos/Gestionnaire"] = "/?gbApercu=1",
        ["/Photos/Index"] = "/Galerie",
        ["/Prestations/Index"] = "/Prestations",
        ["/Promotions/Index"] = "/Promotions",
        ["/Reglages/Index"] = "/Contact",
        ["/Revendeurs/Index"] = "/OuNousTrouver",
        ["/Textes/Index"] = "/",
        ["/Textes/Logo"] = "/"
    };

    /// <summary>Accueil, Carte et Idée nouvelle ont déjà leur propre aperçu ; les écrans privés n'en ont pas.</summary>
    public static string? For(string page) => Pages.GetValueOrDefault(page);
}
