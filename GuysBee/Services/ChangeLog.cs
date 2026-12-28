namespace GuysBee.Services;

public record ChangeItem(string Category, string Text);

public record ChangeRelease(string Title, DateOnly Date, string Summary, IReadOnlyList<ChangeItem> Items);

/// <summary>Évolutions du site, de la plus récente à la plus ancienne.</summary>
public static class ChangeLog
{
    public const string Public = "Site public";
    public const string Admin = "Administration";
    public const string Shop = "Boutique";
    public const string Tech = "Technique";

    public static readonly IReadOnlyList<ChangeRelease> Releases = new List<ChangeRelease>
    {
        new("Fidélité : par commande et sur l'ensemble", new DateOnly(2026, 12, 28),
            "Deux types de cadeaux renouvelables : sur une commande, ou sur l'ensemble des commandes du client connecté.",
            new ChangeItem[]
            {
                new(Admin, "Programme de fidélité : deux listes de cadeaux, l'une sur une commande, l'autre sur les achats cumulés ; l'essai montre le résultat de chacune."),
                new(Admin, "Cadeaux déplaçables d'une liste à l'autre, un par un ou tous ensemble ; les cadeaux existants sont placés sur une commande."),
                new(Admin, "Commandes : les cadeaux à joindre sont mis en évidence, séparés des cadeaux des autres commandes du client."),
                new(Shop, "Une commande reçoit le cadeau de chaque palier atteint ; les achats cumulés repartent à zéro après validation du dernier palier, puis les cadeaux peuvent être gagnés à nouveau."),
                new(Shop, "Paliers cumulés : un chemin de ruches, et l'abeille devient reine au bout."),
                new(Shop, "Carte « Votre programme de fidélité » pour les achats cumulés, avec un point de départ ; le panier en cours garde son abeille à compléter."),
                new(Shop, "Cadeaux débloqués ajoutés au panier avec la mention « Offert ».")
            }),
        new("Programme de fidélité", new DateOnly(2026, 12, 27),
            "Un cadeau offert aux clients connectés selon le montant de leur panier.",
            new ChangeItem[]
            {
                new(Admin, "Page « Programme de fidélité » : paliers de montant, produit de la boutique ou cadeau personnalisé avec photo, essai sur un panier test."),
                new(Shop, "Le cadeau s'affiche dans le panier et s'ajoute gratuitement à la commande.")
            }),
        new("Comptabilité", new DateOnly(2026, 12, 27),
            "Une nouvelle rubrique pour suivre les recettes et les dépenses et créer des factures.",
            new ChangeItem[]
            {
                new(Admin, "Recettes et dépenses : commandes en ligne comptées automatiquement, ventes hors site et dépenses avec justificatif, export pour le comptable."),
                new(Admin, "Factures numérotées à imprimer ou enregistrer en PDF, annulation par avoir."),
                new(Admin, "Factures supprimables après confirmation ; import des anciennes factures (PDF, photo ou liste CSV) et de plusieurs factures fournisseurs à la fois.")
            }),
        new("Carte à partager : votre style", new DateOnly(2026, 12, 27),
            "L'image à partager se personnalise : couleurs, polices, photos, mise en page, décor et modèles.",
            new ChangeItem[]
            {
                new(Admin, "Ambiances prêtes à l'emploi (Miel, Nuit dorée, Nature, Printemps, Fêtes, Lavande, Épurée) et couleurs au choix."),
                new(Admin, "Ambiances des fêtes de l'année (Nouvel An, Chandeleur, Saint-Valentin, Pâques, fête des mères, Noël…) avec textes prêts au choix, petits dessins, guirlande ou cadre."),
                new(Admin, "Idées cadeaux entourées sur l'image, réglages retenus d'une année sur l'autre, création de vos propres fêtes."),
                new(Admin, "Rappel de la prochaine fête sur le tableau de bord et sur la carte."),
                new(Public, "Ambiance de fête affichable sur le site (couleurs et bandeau) pendant les dates choisies."),
                new(Admin, "Page « Thème du site » : choix de la fête, aperçu du site, dates, affichage et retrait."),
                new(Admin, "Choix et cadrage des photos, forme et taille des photos, ordre des blocs, bandeau d'annonce et étiquettes."),
                new(Admin, "Modèles enregistrés sous un nom, dernière présentation retrouvée à chaque visite.")
            }),
        new("Page d'accueil : correction en direct", new DateOnly(2026, 12, 27),
            "La rubrique Accueil montre la vraie page et permet d'en corriger les textes et les prix en les touchant.",
            new ChangeItem[]
            {
                new(Admin, "Page d'accueil : aperçu au format téléphone ou grand écran, chaque élément se corrige en direct puis s'enregistre.")
            }),
        new("Carte à partager : par gamme et en direct", new DateOnly(2026, 12, 27),
            "L'image à partager range les produits par gamme et se corrige en la touchant.",
            new ChangeItem[]
            {
                new(Admin, "Carte à partager : un titre par gamme, et toute une gamme se coche ou se décoche d'un geste."),
                new(Admin, "Correction en direct des textes et des prix sur l'aperçu, avec enregistrement possible sur le site.")
            }),
        new("Plusieurs photos par fiche", new DateOnly(2026, 12, 27),
            "Chaque produit, prestation ou rendez-vous peut désormais montrer plusieurs photos.",
            new ChangeItem[]
            {
                new(Admin, "Photos supplémentaires : ajout de plusieurs photos à la fois, ordre modifiable et retrait en un clic."),
                new(Public, "Grande photo et vignettes sur les produits, prestations, animations, parrainage, actualités, marchés et lieux de revente.")
            }),
        new("Mises en avant et fidélisation", new DateOnly(2026, 12, 26),
            "L'accueil met en valeur toute l'activité, avec des outils simples pour la faire vivre.",
            new ChangeItem[]
            {
                new(Public, "Accueil : cartes parrainage, visites et mariages, offre du moment, marchés de la semaine, avis et actualités."),
                new(Shop, "Fiches produits : étiquettes, où l'acheter près de chez soi et idées à offrir."),
                new(Public, "Menu « Vivre la ruche », pages Actualités et Questions fréquentes, bouton « Nous écrire »."),
                new(Admin, "Bandeaux de saison programmés, cartes, actualités, avis et questions modifiables sans technique."),
                new(Admin, "Conseil du mois et liste des points à corriger sur le tableau de bord.")
            }),
        new("Équipe, newsletter, promotions et famille", new DateOnly(2026, 12, 26),
            "Une touche plus personnelle et de nouveaux outils pour fidéliser, tous réglables depuis l'administration.",
            new ChangeItem[]
            {
                new(Public, "Photos de l'équipe sur l'accueil et sur la page « L'exploitation »."),
                new(Public, "Animations à faire en famille mises en avant."),
                new(Public, "Parrainage : un petit échantillon de miel s'ajoute au nom sur la ruche."),
                new(Admin, "Newsletter : inscription sur le site, liste des inscrits et export pour l'envoi."),
                new(Shop, "Page Promotions : prix réduits selon la saison ou le stock, appliqués au panier.")
            }),
        new("Une administration plus simple", new DateOnly(2026, 12, 26),
            "Des écrans plus courts : on voit d'abord l'essentiel, le reste se déplie quand on en a besoin.",
            new ChangeItem[]
            {
                new(Admin, "Produits : prix et stocks modifiables depuis la liste, une page par produit et un ajout en quelques champs."),
                new(Admin, "Menu du site, boutique, paiement et livraison présentés en résumés, à ouvrir pour modifier."),
                new(Admin, "Version anglaise repliée partout, photos et annonce réorganisées.")
            }),
        new("Historique et dernières retouches", new DateOnly(2026, 11, 14),
            "Suivi des modifications faites en administration, photos du calendrier et filtre rapide sur « Où nous trouver ».",
            new ChangeItem[]
            {
                new(Admin, "Nouvelle rubrique « Historique » : chaque création, modification ou suppression est conservée avec la date et l'auteur."),
                new(Public, "Calendrier de la ruche : la photo du mois s'affiche aussi sur la page d'accueil."),
                new(Public, "Où nous trouver : filtre rapide des marchés et des commerces, carte plus lisible."),
                new(Tech, "Journal automatique branché sur la base de données (AuditInterceptor), champs sensibles exclus.")
            }),
        new("Photos, recadrage et éditeur de texte", new DateOnly(2026, 11, 14),
            "Les photos se recadrent directement depuis l'administration et les textes s'écrivent avec un éditeur plus complet.",
            new ChangeItem[]
            {
                new(Admin, "Recadrage des photos avant l'envoi (outil de recadrage intégré)."),
                new(Admin, "Éditeur de texte enrichi avec bouton image, aperçu avant publication."),
                new(Admin, "Textes du site, page d'accueil, calendrier, gammes et prestations retouchés pour être plus simples à modifier."),
                new(Public, "Mise en page des textes enrichis harmonisée sur les pages du site."),
                new(Tech, "Nettoyage automatique du contenu saisi (HtmlCleaner, RichText) et import des photos en WebP.")
            }),
        new("Annonce, prestations et menu à plusieurs niveaux", new DateOnly(2026, 11, 14),
            "Nouveaux outils pour mettre en avant une information et organiser le site.",
            new ChangeItem[]
            {
                new(Admin, "Annonce du site : titre, message, bouton, dates de début et de fin, présentation, fermeture mémorisée chez le visiteur."),
                new(Admin, "Prestations : création, ordre d'affichage, photo et tarif indicatif."),
                new(Admin, "Menu du site : titres principaux et sous-liens, réorganisables."),
                new(Public, "Page « Prestations personnalisées » et bandeau d'annonce."),
                new(Public, "Boutique : fiches produits et panier retouchés."),
                new(Tech, "Migration automatique de l'ancien menu vers la nouvelle structure.")
            }),
        new("Mot de passe, galerie et textes", new DateOnly(2026, 11, 14),
            "Sécurité du compte et retouches des pages publiques.",
            new ChangeItem[]
            {
                new(Admin, "Menu « Mot de passe » pour changer son mot de passe."),
                new(Admin, "Page d'accueil : étapes « De la fleur au pot » modifiables."),
                new(Admin, "Agenda des marchés et lieux de revente : placement automatique sur la carte."),
                new(Public, "« Nos miels » devient « Nos produits », « Notre histoire » devient « L'exploitation »."),
                new(Public, "Galerie en mosaïque avec visionneuse (flèches, clavier, glissé du doigt)."),
                new(Public, "Où nous trouver : une seule carte pour tous les marchés et commerces."),
                new(Public, "Contact : téléphone retiré, pied de page avec lien Facebook.")
            }),
        new("Agenda par jours, photos et cartes", new DateOnly(2026, 10, 23),
            "Les rendez-vous deviennent récurrents et les lieux s'illustrent de photos et de cartes.",
            new ChangeItem[]
            {
                new(Admin, "Agenda des marchés par jours de la semaine, avec raccourcis Semaine, Week-end, Tous les jours."),
                new(Admin, "Photo, lien Google Maps et précisions pour les marchés et les lieux de revente."),
                new(Admin, "Choix et import de polices, texte du logo modifiable."),
                new(Public, "Où nous trouver : jours, photo, précisions et lien d'itinéraire."),
                new(Tech, "Services MapLinks, WeekDays et GeoLocator ; nouvelles colonnes créées au démarrage.")
            }),
        new("Paiement, facturation et livraison", new DateOnly(2026, 10, 20),
            "La boutique peut encaisser et expédier.",
            new ChangeItem[]
            {
                new(Shop, "Paiement PayPal configurable depuis l'administration."),
                new(Shop, "Facturation et livraison Colissimo (points relais, numéro de suivi)."),
                new(Admin, "Tableau de bord enrichi.")
            }),
        new("Lancement du site", new DateOnly(2026, 10, 18),
            "Première version complète du site GUY's Bee.",
            new ChangeItem[]
            {
                new(Public, "Pages publiques : accueil, produits, galerie, calendrier de la ruche, où nous trouver, contact."),
                new(Public, "Thème miel : alvéoles et dégradés dorés."),
                new(Shop, "Gammes de produits, panier, commande, espace client."),
                new(Admin, "Administration protégée : textes, photos, produits, commandes, messages, réglages."),
                new(Tech, "Contrôle des liens, limite du carrousel, gestion des erreurs d'import.")
            })
    };

    public static readonly string[] Categories = { Public, Admin, Shop, Tech };
}
