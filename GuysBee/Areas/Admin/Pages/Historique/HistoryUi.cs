using GuysBee.Data.Entities;
using GuysBee.Services;

namespace GuysBee.Areas.Admin.Pages.Historique;

public static class HistoryUi
{
    public static string Category(string value) => SiteText.Pick(value, value switch
    {
        ChangeLog.Public => "Public site",
        ChangeLog.Admin => "Admin",
        ChangeLog.Shop => "Shop",
        ChangeLog.Tech => "Technical",
        _ => null
    });

    public static string Action(string value) => SiteText.Pick(value, value switch
    {
        "Création" => "Created",
        "Modification" => "Edited",
        "Suppression" => "Deleted",
        _ => null
    });

    public static string Entity(string value) => value switch
    {
        nameof(GuysBee.Data.Entities.Category) => SiteText.Pick("Catégorie", "Category"),
        nameof(Product) => SiteText.Pick("Produit", "Product"),
        nameof(ProductVariant) => SiteText.Pick("Variante de produit", "Product variant"),
        nameof(ProductBundleItem) => SiteText.Pick("Élément de coffret", "Gift box component"),
        nameof(MediaAsset) => SiteText.Pick("Photo", "Photo"),
        nameof(GalleryPhoto) => SiteText.Pick("Photo supplémentaire", "Extra photo"),
        nameof(Post) => SiteText.Pick("Actualité", "News post"),
        nameof(SalePoint) => SiteText.Pick("Point de vente", "Stockist"),
        nameof(MarketEvent) => SiteText.Pick("Marché", "Market"),
        nameof(SiteSetting) => SiteText.Pick("Réglage du site", "Site setting"),
        nameof(Order) => SiteText.Pick("Commande", "Order"),
        nameof(OrderLine) => SiteText.Pick("Ligne de commande", "Order line"),
        nameof(ShippingMethod) => SiteText.Pick("Mode de livraison", "Delivery method"),
        nameof(ShippingZone) => SiteText.Pick("Zone de livraison", "Delivery zone"),
        nameof(ShippingRate) => SiteText.Pick("Tarif de livraison", "Delivery rate"),
        nameof(ContentPage) => SiteText.Pick("Page de contenu", "Content page"),
        nameof(HomeSection) => SiteText.Pick("Rubrique d'accueil", "Homepage section"),
        nameof(MenuItem) => SiteText.Pick("Lien de menu", "Menu link"),
        nameof(Prestation) => SiteText.Pick("Prestation", "Service"),
        nameof(SponsorshipPlan) => SiteText.Pick("Offre de parrainage", "Sponsorship plan"),
        nameof(Workshop) => SiteText.Pick("Atelier", "Workshop"),
        nameof(WorkshopSession) => SiteText.Pick("Séance d'atelier", "Workshop session"),
        nameof(WorkshopBooking) => SiteText.Pick("Réservation d'atelier", "Workshop booking"),
        nameof(HiveCalendarEntry) => SiteText.Pick("Mois du calendrier de la ruche", "Hive calendar month"),
        nameof(GlossaryTerm) => SiteText.Pick("Terme du glossaire", "Glossary term"),
        nameof(FaqItem) => SiteText.Pick("Question fréquente", "Frequently asked question"),
        nameof(ContactMessage) => SiteText.Pick("Message de contact", "Contact message"),
        nameof(EmailTemplate) => SiteText.Pick("Modèle d'e-mail", "Email template"),
        nameof(CustomerProfile) => SiteText.Pick("Profil client", "Customer profile"),
        nameof(LoyaltyGift) => SiteText.Pick("Cadeau fidélité", "Loyalty gift"),
        nameof(TeamMember) => SiteText.Pick("Membre de l'équipe", "Team member"),
        nameof(FarmValue) => SiteText.Pick("Carte de l'exploitation", "Farm card"),
        nameof(NewsletterSubscriber) => SiteText.Pick("Inscrit à la newsletter", "Newsletter subscriber"),
        nameof(HomeHighlight) => SiteText.Pick("Carte à la une", "Featured card"),
        nameof(Testimonial) => SiteText.Pick("Avis client", "Customer review"),
        nameof(SeasonalMessage) => SiteText.Pick("Bandeau de saison", "Seasonal banner"),
        nameof(AccountingEntry) => SiteText.Pick("Vente ou dépense", "Sale or expense"),
        nameof(Invoice) => SiteText.Pick("Facture", "Invoice"),
        nameof(InvoiceLine) => SiteText.Pick("Ligne de facture", "Invoice line"),
        _ => value
    };

    public static string ReleaseText(string value) => SiteText.Pick(value, EnglishReleases.GetValueOrDefault(value));

    // The shared release notes remain the source of the French text. New notes fall back to French until translated here.
    private static readonly Dictionary<string, string> EnglishReleases = new(StringComparer.Ordinal)
    {
        ["Fidélité : par commande et sur l'ensemble"] = "Loyalty: per order and across orders",
        ["Deux types de cadeaux : sur une commande, ou sur l'ensemble des commandes du client connecté."] =
            "Two gift types: for one order, or across all of the signed-in customer’s orders.",
        ["Programme de fidélité : deux listes de cadeaux, l'une sur une commande, l'autre sur les achats cumulés ; l'essai montre le résultat de chacune."] =
            "Loyalty programme: two gift lists, one per order and one for total purchases; the test shows each result.",
        ["Cadeaux déplaçables d'une liste à l'autre, un par un ou tous ensemble ; les cadeaux existants sont placés sur une commande."] =
            "Gifts can move between lists, one at a time or all together; existing gifts are placed on one order.",
        ["Commandes : les cadeaux à joindre sont mis en évidence, séparés des cadeaux des autres commandes du client."] =
            "Orders: gifts to include are highlighted, separate from gifts on the customer’s other orders.",
        ["Une commande reçoit le cadeau de chaque palier atteint ; chaque cadeau sur les achats cumulés n'est offert qu'une fois."] =
            "An order gets the gift of every tier reached; each gift on total purchases is given only once.",
        ["Paliers cumulés : un chemin de ruches, et l'abeille devient reine au bout."] =
            "Total tiers: a hive path, and the bee becomes queen at the end.",
        ["Carte « Votre programme de fidélité » pour les achats cumulés, avec un point de départ ; le panier en cours garde son abeille à compléter."] =
            "“Your loyalty programme” card for total purchases, with a starting point; the current basket keeps its fill-in bee.",
        ["Cadeaux débloqués ajoutés au panier avec la mention « Offert »."] =
            "Unlocked gifts are added to the basket, marked as free.",
        ["Programme de fidélité"] = "Loyalty programme",
        ["Un cadeau offert aux clients connectés selon le montant de leur panier."] =
            "A free gift for signed-in customers based on their basket amount.",
        ["Page « Programme de fidélité » : paliers de montant, produit de la boutique ou cadeau personnalisé avec photo, essai sur un panier test."] =
            "Loyalty programme page: amount tiers, a shop product or custom gift with a photo, and a test basket.",
        ["Le cadeau s'affiche dans le panier et s'ajoute gratuitement à la commande."] =
            "The gift shows in the basket and is added to the order free of charge.",

        ["Comptabilité"] = "Accounting",
        ["Une nouvelle rubrique pour suivre les recettes et les dépenses et créer des factures."] =
            "A new section to track income and expenses and create invoices.",
        ["Recettes et dépenses : commandes en ligne comptées automatiquement, ventes hors site et dépenses avec justificatif, export pour le comptable."] =
            "Income and expenses: online orders counted automatically, other sales and expenses with receipts, export for the accountant.",
        ["Factures numérotées à imprimer ou enregistrer en PDF, annulation par avoir."] =
            "Numbered invoices to print or save as PDF, cancelled with credit notes.",
        ["Factures supprimables après confirmation ; import des anciennes factures (PDF, photo ou liste CSV) et de plusieurs factures fournisseurs à la fois."] =
            "Invoices can be deleted after confirmation; import past invoices (PDF, photo or CSV list) and several supplier invoices at once.",

        ["Page d'accueil : correction en direct"] = "Home page: live corrections",
        ["La rubrique Accueil montre la vraie page et permet d'en corriger les textes et les prix en les touchant."] =
            "The Home page screen shows the real page and lets you correct its text and prices by touching them.",
        ["Page d'accueil : aperçu au format téléphone ou grand écran, chaque élément se corrige en direct puis s'enregistre."] =
            "Home page: phone or wide-screen preview, where each item is corrected live and then saved.",
        ["Carte à partager : par gamme et en direct"] = "Card to share: by range and edited live",
        ["L'image à partager range les produits par gamme et se corrige en la touchant."] =
            "The shareable image groups products by range and can be corrected by touching it.",
        ["Carte à partager : un titre par gamme, et toute une gamme se coche ou se décoche d'un geste."] =
            "Card to share: one title per range, and a whole range can be ticked or unticked at once.",
        ["Correction en direct des textes et des prix sur l'aperçu, avec enregistrement possible sur le site."] =
            "Correct texts and prices live on the preview, and optionally save them to the site.",
        ["Plusieurs photos par fiche"] = "Several photos per listing",
        ["Chaque produit, prestation ou rendez-vous peut désormais montrer plusieurs photos."] =
            "Each product, service or market can now show several photos.",
        ["Photos supplémentaires : ajout de plusieurs photos à la fois, ordre modifiable et retrait en un clic."] =
            "Extra photos: add several at once, change their order and remove them in one click.",
        ["Grande photo et vignettes sur les produits, prestations, animations, parrainage, actualités, marchés et lieux de revente."] =
            "Large photo with thumbnails on products, services, workshops, sponsorship, news, markets and stockists.",
        ["Mises en avant et fidélisation"] = "Promotion and customer loyalty",
        ["L'accueil met en valeur toute l'activité, avec des outils simples pour la faire vivre."] =
            "The home page shows everything you offer, with simple tools to keep it lively.",
        ["Accueil : cartes parrainage, visites et mariages, offre du moment, marchés de la semaine, avis et actualités."] =
            "Home page: sponsorship, visit and wedding cards, offer of the moment, this week’s markets, reviews and news.",
        ["Fiches produits : étiquettes, où l'acheter près de chez soi et idées à offrir."] =
            "Product pages: labels, where to buy nearby and gift ideas.",
        ["Menu « Vivre la ruche », pages Actualités et Questions fréquentes, bouton « Nous écrire »."] =
            "‘Experience the hive’ menu, News and FAQ pages, and a ‘Contact us’ button.",
        ["Bandeaux de saison programmés, cartes, actualités, avis et questions modifiables sans technique."] =
            "Scheduled seasonal banners, and cards, news, reviews and questions anyone can edit.",
        ["Conseil du mois et liste des points à corriger sur le tableau de bord."] =
            "Monthly tip and a list of things to fix on the dashboard.",

        ["Équipe, newsletter, promotions et famille"] = "Team, newsletter, offers and family activities",
        ["Une touche plus personnelle et de nouveaux outils pour fidéliser, tous réglables depuis l'administration."] =
            "A more personal touch and new ways to keep in touch, all managed from the admin area.",
        ["Photos de l'équipe sur l'accueil et sur la page « L'exploitation »."] =
            "Team photos on the homepage and on ‘The farm’ page.",
        ["Animations à faire en famille mises en avant."] = "Family-friendly activities are highlighted.",
        ["Parrainage : un petit échantillon de miel s'ajoute au nom sur la ruche."] =
            "Sponsorship: a small honey sample comes with your name on the hive.",
        ["Newsletter : inscription sur le site, liste des inscrits et export pour l'envoi."] =
            "Newsletter: sign-up on the site, subscriber list and export for sending.",
        ["Page Promotions : prix réduits selon la saison ou le stock, appliqués au panier."] =
            "Offers page: seasonal or stock-based prices, applied to the basket.",

        ["Une administration plus simple"] = "A simpler admin area",
        ["Des écrans plus courts : on voit d'abord l'essentiel, le reste se déplie quand on en a besoin."] =
            "Shorter screens: the essentials come first and the rest opens when you need it.",
        ["Produits : prix et stocks modifiables depuis la liste, une page par produit et un ajout en quelques champs."] =
            "Products: edit prices and stock from the list, with one page per product and a short form to add one.",
        ["Menu du site, boutique, paiement et livraison présentés en résumés, à ouvrir pour modifier."] =
            "Site menu, shop, payments and delivery are shown as summaries you open to edit.",
        ["Version anglaise repliée partout, photos et annonce réorganisées."] =
            "English fields are folded away everywhere, and photos and announcements are reorganised.",

        ["Historique et dernières retouches"] = "History and finishing touches",
        ["Suivi des modifications faites en administration, photos du calendrier et filtre rapide sur « Où nous trouver »."] =
            "Track changes made in the admin area, see calendar photos and quickly filter ‘Where to find us’.",
        ["Nouvelle rubrique « Historique » : chaque création, modification ou suppression est conservée avec la date et l'auteur."] =
            "New History section: each addition, edit and deletion is logged with its date and author.",
        ["Calendrier de la ruche : la photo du mois s'affiche aussi sur la page d'accueil."] =
            "Hive calendar: the photo of the month also appears on the homepage.",
        ["Où nous trouver : filtre rapide des marchés et des commerces, carte plus lisible."] =
            "Where to find us: quick filters for markets and shops, and a clearer map.",
        ["Journal automatique branché sur la base de données (AuditInterceptor), champs sensibles exclus."] =
            "Changes are logged automatically, with sensitive fields excluded.",

        ["Photos, recadrage et éditeur de texte"] = "Photos, cropping and text editing",
        ["Les photos se recadrent directement depuis l'administration et les textes s'écrivent avec un éditeur plus complet."] =
            "Crop photos directly in the admin area and write content with a fuller text editor.",
        ["Recadrage des photos avant l'envoi (outil de recadrage intégré)."] =
            "Crop photos with the built-in tool before uploading.",
        ["Éditeur de texte enrichi avec bouton image, aperçu avant publication."] =
            "Rich text editor with an image button and a preview before publishing.",
        ["Textes du site, page d'accueil, calendrier, gammes et prestations retouchés pour être plus simples à modifier."] =
            "Site text, the homepage, calendar, product ranges and services are easier to edit.",
        ["Mise en page des textes enrichis harmonisée sur les pages du site."] =
            "Rich text is laid out consistently across the site.",
        ["Nettoyage automatique du contenu saisi (HtmlCleaner, RichText) et import des photos en WebP."] =
            "Entered content is cleaned up automatically and photos are imported as WebP.",

        ["Annonce, prestations et menu à plusieurs niveaux"] = "Announcement, services and multi-level menu",
        ["Nouveaux outils pour mettre en avant une information et organiser le site."] =
            "New tools for highlighting information and organising the site.",
        ["Annonce du site : titre, message, bouton, dates de début et de fin, présentation, fermeture mémorisée chez le visiteur."] =
            "Site announcement: set a title, message, button, start and end dates, and appearance. The site remembers when a visitor dismisses it.",
        ["Prestations : création, ordre d'affichage, photo et tarif indicatif."] =
            "Services: add and reorder services, with a photo and guide price.",
        ["Menu du site : titres principaux et sous-liens, réorganisables."] =
            "Site menu: rearrange main headings and their links.",
        ["Page « Prestations personnalisées » et bandeau d'annonce."] =
            "‘Tailored services’ page and announcement banner.",
        ["Boutique : fiches produits et panier retouchés."] =
            "Shop: updated product pages and basket.",
        ["Migration automatique de l'ancien menu vers la nouvelle structure."] =
            "The old menu moves automatically to the new structure.",

        ["Mot de passe, galerie et textes"] = "Password, gallery and site text",
        ["Sécurité du compte et retouches des pages publiques."] =
            "Account security and updates to public pages.",
        ["Menu « Mot de passe » pour changer son mot de passe."] =
            "Use the Password menu to change your password.",
        ["Page d'accueil : étapes « De la fleur au pot » modifiables."] =
            "Homepage: edit the steps in ‘From flower to jar’.",
        ["Agenda des marchés et lieux de revente : placement automatique sur la carte."] =
            "Markets and stockists are placed on the map automatically.",
        ["« Nos miels » devient « Nos produits », « Notre histoire » devient « L'exploitation »."] =
            "‘Our honeys’ becomes ‘Our products’, and ‘Our story’ becomes ‘The farm’.",
        ["Galerie en mosaïque avec visionneuse (flèches, clavier, glissé du doigt)."] =
            "Mosaic gallery with a photo viewer you can navigate with arrows, a keyboard or a swipe.",
        ["Où nous trouver : une seule carte pour tous les marchés et commerces."] =
            "Where to find us: one map for all markets and shops.",
        ["Contact : téléphone retiré, pied de page avec lien Facebook."] =
            "Contact: removed the phone number and added a Facebook link to the footer.",

        ["Agenda par jours, photos et cartes"] = "Weekly schedule, photos and maps",
        ["Les rendez-vous deviennent récurrents et les lieux s'illustrent de photos et de cartes."] =
            "Events can recur, and photos and maps help visitors find each location.",
        ["Agenda des marchés par jours de la semaine, avec raccourcis Semaine, Week-end, Tous les jours."] =
            "Set market days by day of the week, with shortcuts for Weekdays, Weekend and Every day.",
        ["Photo, lien Google Maps et précisions pour les marchés et les lieux de revente."] =
            "Add a photo, Google Maps link and notes for markets and stockists.",
        ["Choix et import de polices, texte du logo modifiable."] =
            "Choose and import fonts, and edit the logo text.",
        ["Où nous trouver : jours, photo, précisions et lien d'itinéraire."] =
            "Where to find us: days, photos, notes and directions.",
        ["Services MapLinks, WeekDays et GeoLocator ; nouvelles colonnes créées au démarrage."] =
            "Added tools for map links, days of the week and location lookup. The site prepares new data fields at startup.",

        ["Paiement, facturation et livraison"] = "Payment, invoicing and delivery",
        ["La boutique peut encaisser et expédier."] = "The shop can take payments and dispatch orders.",
        ["Paiement PayPal configurable depuis l'administration."] = "Set up PayPal payments in the admin area.",
        ["Facturation et livraison Colissimo (points relais, numéro de suivi)."] =
            "Invoicing and Colissimo delivery, with collection points and tracking numbers.",
        ["Tableau de bord enrichi."] = "More information on the dashboard.",

        ["Lancement du site"] = "Site launch",
        ["Première version complète du site GUY's Bee."] = "First complete version of the GUY's Bee website.",
        ["Pages publiques : accueil, produits, galerie, calendrier de la ruche, où nous trouver, contact."] =
            "Public pages: homepage, products, gallery, hive calendar, where to find us and contact.",
        ["Thème miel : alvéoles et dégradés dorés."] = "Honey-inspired styling with honeycomb patterns and golden gradients.",
        ["Gammes de produits, panier, commande, espace client."] = "Product ranges, basket, ordering and customer accounts.",
        ["Administration protégée : textes, photos, produits, commandes, messages, réglages."] =
            "Protected admin area for site text, photos, products, orders, messages and settings.",
        ["Contrôle des liens, limite du carrousel, gestion des erreurs d'import."] =
            "Link checks, a limit on carousel photos and handling for import errors."
    };
}
