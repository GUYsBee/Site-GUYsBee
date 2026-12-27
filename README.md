# GUY's Bee : site vitrine et boutique d'un apiculteur

et sera complété d'une boutique en ligne (panier, commande, comptes clients, paiement PayPal à brancher)

Le site est **administrable sans toucher au code** : textes, photos, prix et stocks se modifient depuis une interface web (`/Admin`).

## Fonctionnalités

### Site public
- **Accueil** : diaporama manuel avec flèches de navigation, miels, ruche du mois et aperçu de la galerie. La ruche du mois et la galerie s'affichent côte à côte sur grand écran.
- **Nos miels** : miel de printemps, d'acacia, de montagne, de fleurs sauvages (pots de 500 g et 1 kg).
- **Boutique** : produits regroupés par **gamme** (miels, cire, propolis...), barre de gammes et page par gamme (`/Produits?gamme=slug`) avec libellé et introduction.
- **La ruche au fil des saisons**
- **Galerie** photos, **Où nous trouver**, **Contact** (anti-spam intégré).
- **Pages éditables** : histoire, conditions de vente, mentions légales, confidentialité.
- **L'équipe** : photos et rôles des personnes de l'exploitation, sur l'accueil et sur « L'exploitation ».
- **Animations** : les activités à faire en famille sont mises en avant.
- **Promotions** (`/Promotions`) : prix réduits affichés à côté du prix habituel barré et appliqués au panier ; le lien du menu n'apparaît que lorsqu'une offre est en cours.
- **Newsletter** : inscription avec accord explicite en bas de chaque page.
- Thème jaune et noir inspiré du logo, accessible (contrastes, navigation clavier, `alt` sur les images), responsive.
- Sur l’accueil, la bannière occupe toute la largeur ; les sections s’élargissent avec l’écran en conservant des marges latérales.

### Administration (`/Admin`)
- Connexion sécurisée (ASP.NET Core Identity, verrouillage après 5 échecs).
- **Photos** : envoi de nouvelles photos, import du dossier d'origine, conversion automatique en WebP (480 / 800 / 1200 px), détection des doublons, publication. La liste montre chaque photo en résumé ; légende, description, thème et saison s'ouvrent avec « Modifier ».
- **Recadrage des photos** : à l'envoi, cliquez sur « Valider » dans l'outil de recadrage, puis enregistrez le formulaire. Sur les cartes de parrainage, d'animations, de prestations, du calendrier, des actualités et de mises en avant, tout le cadrage choisi reste visible, même si la photo est en portrait. Les petites vignettes, portraits ronds et bandeaux décoratifs gardent leur propre format.
- **Produits, prix et stocks** (`/Admin/Miels`) : liste des produits avec prix et stock de chaque pot modifiables directement, puis un seul bouton pour enregistrer. Les prix s'écrivent avec une virgule ou un point. « Modifier la fiche » ouvre la page du produit (visibilité, nom, photo choisie en vignettes, pots, textes facultatifs, version anglaise repliée) ; « Ajouter un produit » demande seulement l'essentiel et le crée masqué.
- **Gammes** (onglet de la même rubrique) : création, modification, ordre et suppression (refusée tant que des produits y sont rangés). Chaque gamme possède un **libellé de menu** : le renseigner crée/renomme automatiquement son lien dans le menu, le vider le retire.
- **Menu du site** : liste courte des liens du menu principal et du bas de page, ordre par flèches ; « Modifier » ouvre le texte, la page choisie dans une **liste déroulante** (pages du site, gammes, pages de contenu) et la visibilité.
- **Page d'accueil** : blocs et textes restent réglables dans **Accueil**. Cette rubrique affiche aussi la vraie page (format téléphone ou grand écran) : toucher un élément permet de corriger en direct ses textes et ses prix, puis « Enregistrer sur le site ». Les textes à mise en forme riche, les photos et les textes fixes (surtitre du bandeau, boutons standards) ne se modifient pas ainsi. Choisissez les photos du bandeau (jusqu'à 5) depuis **Photos**. Chaque bloc produits met en avant les cinq premiers produits actifs de la gamme choisie, dans l'ordre du catalogue. Les autres produits se déplient sur place et la liste complète reste accessible par le bouton du bloc.
- **Textes du site** avec éditeur visuel (TinyMCE), HTML assaini côté serveur.
- **Messages** reçus par le formulaire de contact, **Réglages** (coordonnées, bandeau d'annonce).
- **L’équipe** (`/Admin/Equipe`) : ajout, photo, rôle, ordre et visibilité. Une nouvelle fiche reste masquée tant qu'elle n'est pas cochée « visible ». Demandez l'accord de chaque personne avant de publier sa photo.
- **Promotions** (`/Admin/Promotions`) : par pot, prix réduit, dates de début et de fin, seuil de stock qui arrête l'offre, étiquette. Le prix barré doit être le plus bas pratiqué durant les 30 jours précédant l'offre.
- **Newsletter** (`/Admin/Newsletter`) : texte du formulaire, activation, inscrits et export CSV à importer dans un service d'envoi (Brevo, par exemple). Le site n'envoie pas d'e-mails lui-même.
- **Idée nouvelle** : dix réglages indépendants, désactivés au départ (comparatif des miels, raccourcis d’accueil, récolte, occasions cadeaux, prochain marché, parrainage, petits pots, première visite, présentation de la newsletter et QR codes). La liste indique quelles idées sont activées ; sélectionnez-en une pour lire sa description, voir ce qui change sur le site et modifier ses réglages. Le prochain marché suit automatiquement l’agenda. Pour les QR codes produit, renseignez l’adresse HTTPS publique et activez leur téléchargement pour obtenir un PNG par produit visible. Pour un QR code personnalisé, collez un lien web complet (HTTP ou HTTPS, par exemple un profil Instagram) et téléchargez le PNG sans activer ni enregistrer les réglages produit. Une impression conserve le lien utilisé au téléchargement.
- **Ce que ça change sur votre site** : chaque idée affiche les vraies pages concernées, au format téléphone, « Aujourd’hui » et « Avec l’idée », avec la zone nouvelle encadrée en orange. Choisissez un exemple rempli ou votre saisie (mise à jour pendant la frappe) ; la liste indique ce qu’il reste à remplir. **Voir en plein écran** agrandit la comparaison d’une page ; **Avec l’idée seulement** n’affiche alors que le résultat, sur toute la largeur. Fermez avec **Fermer le plein écran** ou la touche Échap (le bouton n’est pas proposé si le navigateur ne gère pas le plein écran). Pour les QR codes, l’aperçu montre le pot et la page ouverte après le scan. L’aperçu n’est visible que par l’administrateur et n’enregistre rien : seul l’enregistrement d’une idée activée la publie.
- **Repères de dégustation** : dans **Idée nouvelle → Quel miel choisir ?**, activez l’affichage et renseignez les repères connus (intensité, texture, notes dominantes, idées d’accord). Un seul miel suffit pour enrichir sa fiche ; le comparatif du catalogue apparaît à partir de deux miels visibles renseignés.
- **Petits pots personnalisés** : ajoutez une photo de vos réalisations dans **Idée nouvelle → Des petits pots pour vos invités**. Le bouton de devis sur **Prestations** ouvre le formulaire de contact avec le sujet prérempli et invite le client à préciser la date, la quantité et l’étiquette. La demande arrive dans **Messages**.
- Pour mettre en avant le travail au rucher, choisissez une photo publiée dans **Photos → Carrousel de la page d’accueil** et placez-la avant les autres photos du carrousel dans le gestionnaire. Pour un coffret, ajoutez-le à la gamme **Idées cadeaux** avec sa composition, le poids des pots, son prix et son stock réel avant de le rendre visible.
- Pour proposer un produit existant dans **Idées cadeaux** sans changer sa gamme, cochez **Aussi dans « Idées cadeaux »** dans la liste **Produits** puis enregistrez (ou activez le même réglage dans sa fiche).
- Les photos du bandeau défilent automatiquement toutes les six secondes. La commande **Mettre les photos en pause**, sous le bandeau, arrête le défilement ; la préférence système de mouvement réduit le désactive.
- **Animations** : la case « À faire en famille » met une activité en avant.
- **Tableau de bord** : tâches à traiter, raccourcis pour les mises à jour courantes et accès direct aux dernières commandes et aux derniers messages. Dépliez « Pour bien démarrer » ou « État de la boutique » pour consulter la configuration.
- **Carte à partager** (`/Admin/Carte`, rubrique « Génération carte GUY's Bee ») : image PNG des produits avec leurs prix, des prestations, des animations et des parrainages, pour les réseaux sociaux (portrait, carré ou story). Les produits sont présentés par gamme, avec un titre pour chacune (ou tous ensemble, au choix). Toucher un texte ou un prix sur l'aperçu permet de le corriger en direct ; « Enregistrer aussi sur le site » reporte les noms (gammes, produits, formats, activités) et les prix, les titres et messages de l'image restant propres à l'image. Les lignes et les textes se choisissent avant de télécharger ; un QR code peut être ajouté en bas de l'image (lien et petit texte au choix) ; le bouton « Partager » apparaît sur les appareils qui le permettent (le plus souvent les téléphones, en HTTPS).
  - **Apparence** : ambiances prêtes à l'emploi et couleurs au choix (le texte passe automatiquement en clair ou en foncé pour rester lisible), polices et taille des titres, choix, cadrage et zoom des photos (haut de l'image et chaque produit), colonnes, place, forme et taille des photos, ordre des gammes et des activités, logo, nid d'abeille, coulures, bandeau d'annonce et étiquettes (Nouveau, Coup de cœur, Promo ou texte libre). Toucher le haut de l'image ou un produit propose de changer sa photo.
  - **Modèles** : la dernière présentation est retenue sur l'appareil ; des modèles nommés (20 au plus, réglage `carte.templates`, inclus dans la sauvegarde) se retrouvent sur tous les appareils. Les prix viennent toujours du site.
- **Menu de gestion** : commandes et messages sont accessibles directement. Les autres pages se trouvent dans des rubriques à déplier ; celle de la page en cours s’ouvre automatiquement. Le fil d’Ariane situe la page et ramène au tableau de bord. Sur téléphone, le bouton « Menu » ouvre la navigation ; la touche Échap la referme.
- **Animations** : les en-têtes, cartes et espaces de travail apparaissent progressivement au défilement. Une ligne en haut indique la progression dans les navigateurs compatibles. Si votre appareil est réglé pour réduire les mouvements, les animations ne sont pas jouées et le contenu reste visible.
- **Cartes et formulaires** : les listes de contenu (accueil, marchés, revendeurs, calendrier, prestations, animations et parrainage) affichent leurs titres en premier. Dépliez une carte pour accéder à sa modification. Les actions de suivi des commandes et de traitement des messages restent visibles.
- **Saisie simplifiée** : partout, les champs anglais sont rangés dans « Version anglaise (facultative) », repliée par défaut, et les réglages rarement utiles sont repliés eux aussi. Un champ anglais vide reprend le contenu français sur le site ; les traductions ne sont pas générées automatiquement. Le sélecteur **FR / EN** de l'administration reprend la préférence de langue du site. Dans **Textes et logo**, les pages affichent l'état de leur traduction.
- **Commandes** : suivi des commandes, statuts et numéros de suivi.
- **Comptabilité** (rubrique du menu) : une aide au suivi, qui ne remplace ni un comptable ni un logiciel de comptabilité certifié.
  - **Recettes et dépenses** (`/Admin/Comptabilite`) : les commandes en ligne payées sont comptées automatiquement (à la date du paiement) ; les commandes annulées ou remboursées ne le sont pas. Ajoutez les ventes hors site et les dépenses, avec au besoin une photo ou un PDF du justificatif (10 Mo maximum). Totaux par mois et par année, export CSV ouvrable dans Excel.
  - **Factures** (`/Admin/Comptabilite/Factures`) : à partir d'une commande payée, d'une vente saisie ou de zéro, à imprimer ou enregistrer en PDF depuis le navigateur. Les informations de facturation (**Paiement et livraison → Facturation**) doivent d'abord être complètes. Numérotation continue par année ; une facture émise ne se modifie pas, elle s'annule par un avoir. Un seul taux de TVA s'applique par facture.
  - **Suppression** : possible après confirmation, surtout pour effacer des essais (elle crée un trou dans la numérotation si la facture n'est pas la dernière, et une facture envoyée à un client doit plutôt recevoir un avoir). L'avoir lié et la recette créée par la facture sont supprimés avec elle ; la suppression reste tracée dans l'**Historique**.
  - **Import** : une ancienne facture en PDF ou en photo (numéro, date, client, montant), ou une liste CSV (colonnes `Numéro;Date;Client;Montant;Adresse`, modèle téléchargeable). Ces factures gardent leur numéro, les doublons sont ignorés, et l'ajout aux recettes est facultatif. Pour les fournisseurs, envoyez jusqu'à 20 fichiers d'un coup : chacun devient une dépense « à compléter » jusqu'à la saisie de son montant.
  - Les justificatifs sont enregistrés dans `GuysBee/App_Data/justificatifs/` (hors de la partie publique, exclus du dépôt) et inclus dans la **Sauvegarde du site**. En production, ce dossier doit être conservé d'un déploiement à l'autre.
- **Boutique en ligne** : activation de la commande, comptes clients, historique, modes de livraison (retrait sur place, Colissimo à domicile, point relais, tournée locale) avec tarifs par zone ou par tranche de poids, livraison offerte à partir d'un montant, délais et messages.
- **Paiement et livraison** (`/Admin/Integrations`), en parties repliables avec leur état en clair :
  - **PayPal** : activation, mode test (sandbox) ou réel, identifiant client, clé secrète, devise, nom affiché, test de connexion.
  - **Facturation** : identité du vendeur, SIRET, TVA (non applicable ou taux), préfixe de numérotation, conditions de paiement, message de bas de facture.
  - **Colissimo et points relais** : identifiants Colissimo avec test de connexion, carte de choix du point relais pendant la commande, lien de recherche de repli, adresse d'expédition, poids de l'emballage, poids maximum d'un colis, signature, assurance.
  - Les secrets (clé PayPal, mot de passe Colissimo) sont **chiffrés** (Data Protection) et jamais réaffichés.

### Points relais en direct

Dans **Admin → Boutique en ligne → Ajouter une livraison en point relais**, choisissez une offre via Boxtal ou une offre **contrat direct**. Le mode est ajouté inactif : renseignez son prix, son délai et, si souhaité, le seuil de livraison offerte avant de l’activer. Le widget Colissimo existant reste indépendant.

Dans **Admin → Paiement, facturation et livraison**, renseignez les accès et lancez un test de recherche par offre et code postal avant d’activer les modes dans la boutique.

- **Boxtal** (Mondial Relay, Chronopost et Colissimo) : saisissez la clé d’accès et la clé secrète de votre [application Boxtal API v3](https://developer.boxtal.com/fr/fr/apiv3/guide/auth-api-v3). Le test est disponible dans l’administration avec les clés de test ; les offres Boxtal en mode test ne s’affichent dans la boutique qu’en développement.
- **Relais Colis** : demandez au [service professionnel Relais Colis](https://relaiscolis.com/offer) la clé Live Mapping et le code enseigne. Ce réseau n’utilise pas le compte Boxtal.
- **Contrats directs** : ouvrez **Admin → Paiement, facturation et livraison → Contrats transporteur directs**. Pour [Mondial Relay](https://connect.mondialrelay.com/), utilisez le code enseigne et la clé privée du Web Service, pas le mot de passe de connexion au portail. Pour **Chronopost Relais 13** ou **Shop2Shop**, utilisez le numéro de compte, le mot de passe Web Services et le code produit correspondant (code service si fourni) ; l’offre doit être autorisée à rechercher les relais sur ce contrat. Pour **Colissimo Point Retrait**, utilisez une clé API Colissimo autorisée à accéder au Web Service Point Retrait. Testez chaque contrat direct avant de l’activer ; son tarif et son activation sont indépendants de Boxtal.
- Les clés saisies dans le back-office sont chiffrées avec Data Protection, jamais réaffichées, et priment sur la configuration de l’hébergeur. Si vous les retirez, le site reprend les accès fournis par User Secrets ou variables d’environnement, s’ils existent (`Boxtal__AccessKey`, `Boxtal__SecretKey`, `Boxtal__UseSandbox`, `RelaisColis__MappingKey`, `RelaisColis__StoreCode`). Ne journalisez pas l’URL sortante Relais Colis : son API impose la clé dans la chaîne de requête.

À la commande, le client lance une recherche par code postal français et choisit un point dans la liste. Le point est revérifié avant l’enregistrement ; le nom, l’adresse et la référence figurent dans la commande. Les tarifs sont ceux de la boutique : cette intégration ne compare pas les prix des transporteurs et ne crée ni envoi ni étiquette.

### À venir
Branchement du paiement PayPal dans le tunnel de commande (les réglages sont prêts, la commande reste pour l'instant « en attente »), génération automatique des factures à la commande et étiquettes Colissimo, e-mails de commande, journal d'actualités, SEO (sitemap, JSON-LD), bandeau cookies. Voir [`PLAN.md`](PLAN.md).

### Production : clés de chiffrement
Les secrets enregistrés depuis l'administration sont chiffrés avec les clés Data Protection d'ASP.NET Core. En production, configurez un stockage durable de ces clés (dossier persistant, base ou coffre) : sans cela, les secrets deviendront illisibles après un redéploiement et il faudra les saisir à nouveau.

## Présentation animée

Ouvrez [`presentation/index.html`](presentation/index.html) dans un navigateur (double-clic, sans serveur) : visite du site et de tous les écrans de l'administration (menu, sous-pages, fenêtres d'édition), avec recherche, visite automatique et **mode présentation** (← → pour les sections, ↑ ↓ pour les écrans). Les captures (`presentation/assets/screens`) utilisent des données fictives ; refaites-les si les écrans changent. La page n'est pas publiée avec le site.

## Technologies
- .NET 10, **ASP.NET Core Razor Pages**
- Entity Framework Core + **SQLite** (développement)
- ASP.NET Core Identity
- SkiaSharp (images), HtmlSanitizer, TinyMCE (via LibMan)

## Installation en local

### Prérequis
- [SDK .NET 10](https://dotnet.microsoft.com/download)
- Visual Studio 2026 (ou `dotnet` en ligne de commande)
- Git

### Étapes

```powershell
# 1. Récupérer le projet
git clone https://github.com/theleon187-cpu/GuysBee.git
cd GuysBee

# 2. (Facultatif) Ajouter les photos et le logo, voir plus bas

# 3. Lancer le site
dotnet run --project GuysBee
```

Au premier lancement, le site :
1. crée la base SQLite `guysbee.db` ;
2. insère les données de départ (miels, prix, pages, calendrier, FAQ, menu) ;
3. crée le compte administrateur.

L'éditeur visuel de l'admin (TinyMCE et sa traduction française) est téléchargé automatiquement à la première compilation, d'après `libman.json` : une connexion Internet est nécessaire cette fois-là.

### Récupérer et changer de branche

Une branche correspond à une version du **code**. Les branches publiées sont visibles sur [GitHub](https://github.com/theleon187-cpu/GuysBee/branches).

| Branche | Contenu | Disponibilité |
|---|---|---|
| `main` | Branche principale, utilisée par défaut au clonage | GitHub : `origin/main` |
| `v2` | Version 2, avant la refonte de l'accueil | GitHub : `origin/v2` |
| `v3` | Refonte de l'interface d'après la maquette | Locale uniquement au moment de la rédaction. Elle sera récupérable après publication sur GitHub. |

#### Depuis VS Code

1. **Première récupération** : appuyez sur `Ctrl+Maj+P`, choisissez **Git: Clone** (ou **Git : Cloner**), puis collez `https://github.com/theleon187-cpu/GuysBee.git`. Choisissez un dossier de destination, puis ouvrez le projet cloné. Si le dépôt est privé, votre compte GitHub doit y avoir accès.

   ![VS Code : invite de clonage avec un champ pour l'URL du dépôt](https://code.visualstudio.com/assets/docs/sourcecontrol/repos-remotes/github-clone.png)

2. **Projet déjà ouvert** : arrêtez le site (`Maj+F5`) et vérifiez dans **Contrôle de code source** (`Ctrl+Maj+G`) qu'il ne reste pas de modification à conserver. Si nécessaire, enregistrez vos changements dans un commit ou [mettez-les de côté](https://code.visualstudio.com/docs/sourcecontrol/branches-worktrees#_manage-stashes) avant de changer de branche.
3. Via `Ctrl+Maj+P`, lancez **Git: Fetch** (**Récupérer**) pour actualiser la liste des branches GitHub. Cela ne change ni la branche ouverte ni vos fichiers.
4. Cliquez sur **le nom de la branche en bas à gauche**. Choisissez `v2` si elle existe localement, sinon `origin/v2` pour créer automatiquement la branche locale correspondante. Vérifiez que `v2` s'affiche en bas à gauche avant de relancer le site. Pour revenir à la version principale, choisissez `main`.

   ![VS Code : branche courante visible dans la barre d'état et dans le panneau de contrôle de code source](https://code.visualstudio.com/assets/docs/sourcecontrol/branches-worktrees/current-branch.png)

*Captures d'exemple issues de la documentation officielle de VS Code : [cloner un dépôt](https://code.visualstudio.com/docs/sourcecontrol/repos-remotes#_clone-repositories) et [changer de branche](https://code.visualstudio.com/docs/sourcecontrol/branches-worktrees#_switch-between-branches). Les noms affichés dans les captures sont des exemples.*

#### Depuis le terminal

Dans le dossier du dépôt déjà cloné :

```powershell
git status
git fetch origin
git branch -a

# Premier passage sur v2, si cette branche n'existe pas encore en local
git switch --track origin/v2

# Passages suivants : utilisez git switch v2, ou git switch main pour revenir
```

Si une branche n'apparaît ni dans `git branch -a` après récupération ni sur [GitHub](https://github.com/theleon187-cpu/GuysBee/branches), elle n'est pas récupérable depuis GitHub sous ce nom.

Pour comparer deux versions **sans partager les mêmes données locales**, utilisez un second dossier. Depuis le dossier parent du projet :

```powershell
git clone --branch v2 https://github.com/theleon187-cpu/GuysBee.git GuysBee-v2
```

Ouvrez `GuysBee-v2` dans une autre fenêtre VS Code. Chaque clone utilise sa propre base SQLite par défaut. Git ne récupère pas les bases locales, les photos importées ni les secrets. Arrêtez le premier site avant de lancer le second s'ils utilisent les mêmes ports.

### Mettre à jour le projet (pull) et envoyer ses changements (push)

```powershell
# Vérifier la branche active, puis mettre à jour uniquement cette branche
git branch --show-current
git pull --ff-only

# Envoyer les commits de la branche active après les avoir vérifiés
git push
```

Ces commandes supposent que la branche locale suit déjà sa branche GitHub. `--ff-only` refuse la mise à jour si une fusion serait nécessaire. Pour publier une nouvelle branche locale, vérifiez d'abord son nom et que vos changements sont bien dans un commit, puis utilisez **Publier la branche** dans VS Code, ou `git push -u origin HEAD` dans le terminal.

Avec Visual Studio : ouvrez `GuysBee.slnx` puis lancez

Avec VS Code : voir la section [Lancer avec VS Code](#lancer-avec-vs-code).

### Lancer avec VS Code

Ce guide est écrit pour les personnes qui ne sont pas développeurs. Il suffit de suivre les étapes dans l'ordre, sans rien modifier dans le code. Comptez environ 20 minutes la première fois, et moins d'une minute ensuite.

> Les textes entre accents graves (`comme ceci`) sont des **commandes** : copiez-les telles quelles dans le terminal, puis appuyez sur **Entrée**.

#### Partie 1 : installer les logiciels (une seule fois)

Installez ces trois programmes avec les options proposées par défaut (bouton « Suivant » jusqu'à la fin) :

1. [Visual Studio Code](https://code.visualstudio.com/) : l'éditeur qui permet de lancer le site.
2. [SDK .NET 10](https://dotnet.microsoft.com/download) : le moteur qui exécute le site. Choisissez « SDK », pas « Runtime ».
3. [Git](https://git-scm.com/downloads) : pour récupérer le projet.

Redémarrez ensuite l'ordinateur.

#### Partie 2 : récupérer et ouvrir le projet (une seule fois)

1. Ouvrez VS Code, puis le menu **Terminal > Nouveau terminal**. Un panneau apparaît en bas de la fenêtre.
2. Choisissez le dossier où placer le projet (par exemple `C:\Sites`) :
   ```powershell
   mkdir C:\Sites
   cd C:\Sites
   ```
3. Récupérez le projet :
   ```powershell
   git clone https://github.com/theleon187-cpu/GuysBee.git
   ```
4. Menu **Fichier > Ouvrir un dossier...**, sélectionnez `C:\Sites\GuysBee`, puis cliquez sur **Oui, je fais confiance aux auteurs**.
   Vous devez voir `GuysBee.slnx` et `README.md` dans la liste de gauche. Sinon, vous avez ouvert le mauvais dossier.
5. En bas à droite, VS Code propose d'**installer les extensions recommandées** : cliquez sur **Installer**. Sinon, ouvrez l'onglet Extensions (`Ctrl+Maj+X`) et installez **C# Dev Kit**. Attendez la fin de l'installation.

Pour ouvrir une autre version que `main`, suivez [Récupérer et changer de branche](#récupérer-et-changer-de-branche) avant de démarrer le site.

#### Partie 3 : préparer le site (une seule fois)

Dans le terminal de VS Code (**Terminal > Nouveau terminal**), autorisez la connexion sécurisée locale (Windows peut demander confirmation : répondez **Oui**) :

```powershell
dotnet dev-certs https --trust
```

L'éditeur de texte de l'administration se télécharge tout seul au premier démarrage (connexion Internet nécessaire).

#### Partie 4 : démarrer le site (à chaque fois)

1. Ouvrez le dossier `GuysBee` dans VS Code.
2. Appuyez sur la touche **F5** (ou menu **Exécuter > Démarrer le débogage**).
3. Si VS Code demande de choisir un environnement, sélectionnez **GuysBee (https/http)**.
4. Patientez : la première fois, la préparation prend 1 à 2 minutes. Le navigateur s'ouvre ensuite sur le site.

Au tout premier démarrage, le site crée lui-même sa base de données et le compte administrateur. Aucune action n'est nécessaire.

- **Site** : `https://localhost:7080`
- **Administration** : `https://localhost:7080/Admin` (identifiants dans la section ci-dessous)

Pour **arrêter** le site : cliquez sur le carré rouge de la barre d'outils en haut de l'écran, ou appuyez sur `Maj+F5`.

#### Un problème ?

| Ce que vous voyez | Ce qu'il faut faire |
|---|---|
| `dotnet` n'est pas reconnu | Le SDK .NET n'est pas installé, ou l'ordinateur n'a pas été redémarré. Refaites la partie 1. |
| `git` n'est pas reconnu | Installez Git, puis fermez et rouvrez VS Code. |
| `libman` n'est pas reconnu | Inutile désormais : la compilation télécharge l'éditeur. |
| Le navigateur affiche « connexion non sécurisée » | Refaites la partie 3, puis fermez et rouvrez le navigateur. |
| F5 propose « Installer C# Dev Kit » | Installez l'extension (partie 2, étape 5), attendez la fin, puis réessayez. |
| `Address already in use` (port déjà utilisé) | Le site tourne déjà : arrêtez-le (`Maj+F5`) ou fermez l'autre fenêtre VS Code. |
| L'éditeur de texte de l'administration ne s'affiche pas | Vérifiez la connexion Internet, puis menu **Terminal > Exécuter la tâche... > build** et relancez le site. |
| Les photos ou textes modifiés ont disparu | Ils sont stockés dans le fichier `GuysBee/guysbee.db`. Ne le supprimez pas. |

Pour obtenir de l'aide, copiez le texte rouge affiché dans le terminal et envoyez-le avec une capture d'écran.

Pour les développeurs : rechargement à chaud via **Terminal > Exécuter la tâche > watch**, ou `dotnet run --project GuysBee` sans débogueur.

### Connexion à l'administration
Rendez-vous sur `https://localhost:<port>/Admin`.

| Environnement | Identifiant | Mot de passe |
|---|---|---|
| Développement | `admin@guysbee.local` | `guy` (temporaire, à changer) |

> Le mot de passe `guy` n'est accepté qu'en **développement** (`appsettings.Development.json`). En production, une politique stricte s'applique et le mot de passe doit être fourni par configuration (voir ci-dessous). Si la base existe déjà avec un autre administrateur, supprimez `guysbee.db` pour la recréer.

### Photos et logo
`GuysBee/wwwroot/img/logo.jpg`
- **Photos d'origine** : placez-les dans `GuysBee/posts/` (ce dossier n'est pas versionné), puis dans l'administration : **Photos > Importer le dossier des photos**. Les doublons sont ignorés. Les photos arrivent en brouillon : ajoutez une description puis publiez-les.
- Un outil facultatif analyse les photos : `dotnet run Tools/AnalyseMedias.cs` (rapport dans `Content/analyse-techniques.md`).

### Configuration
| Clé | Rôle |
|---|---|
| `ConnectionStrings:Default` | Chaîne de connexion (défaut : `Data Source=guysbee.db`) |
| `Admin:Email` / `Admin:Password` | Compte administrateur créé au premier démarrage |
| `Media:SourceFolder` | Dossier des photos à importer (défaut : `GuysBee/posts`) |

Pour ne pas stocker de secret dans le dépôt, utilisez les User Secrets :

```powershell
cd GuysBee
dotnet user-secrets set "Admin:Email" "vous@exemple.fr"
dotnet user-secrets set "Admin:Password" "UnMotDePasseSolide!"
```

Si aucun mot de passe n'est configuré en production, un mot de passe aléatoire est généré et affiché une seule fois dans les journaux.

### Migrations de base de données
Tant qu'aucune migration n'existe, le schéma est créé automatiquement et les colonnes ajoutées ensuite (`MediaAssets.ShowInHero`, `Categories.MenuLabel`) le sont par `ALTER TABLE` au démarrage (`DbInitializer`). Pour passer aux migrations :

```powershell
dotnet tool install --global dotnet-ef
dotnet ef migrations add Initial --project GuysBee
```

## Structure du projet

```
GuysBee/
├─ GuysBee/                  Projet web Razor Pages
│  ├─ Areas/Admin/           Administration
│  ├─ Components/            View components (menu)
│  ├─ Data/                  DbContext, entités, données de départ
│  ├─ Pages/                 Pages publiques
│  ├─ Services/              Images, assainissement HTML, calcul de livraison
│  └─ wwwroot/               CSS, JS, médias générés
├─ Content/                  Notes éditoriales, analyse des médias, produits
├─ Tools/                    Outils (analyse des photos)
├─ .github/                  Instructions Copilot, agents, skills
└─ PLAN.md                   Plan de réalisation et avancement
```

## Contribuer
Le plan, les décisions et l'avancement sont dans [`PLAN.md`](PLAN.md). Conventions : Razor Pages uniquement, CSS additif avec classes préfixées `gb-`, aucun style inline, secrets hors dépôt.

## Licence
Projet privé pour GUY's Bee. Tous droits réservés. Les photos et le logo appartiennent à leur propriétaire.
