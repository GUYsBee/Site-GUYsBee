# GUY's Bee

Site vitrine et boutique en ligne d'un apiculteur, développé avec **ASP.NET Core Razor Pages** et **.NET 10**.

Le contenu est administrable sans modifier le code : produits, prix, stocks, textes, photos, menus, marchés, animations, paiements, livraisons, commandes et informations comptables.

![Accueil du site](docs/screenshots/accueil.png)

## État actuel

Le code source présent dans ce dépôt a été relu en décembre 2026. Les principaux parcours vérifiés sont :

- affichage public en français et en anglais ;
- gestion du catalogue, du panier et des commandes ;
- calcul de la livraison, y compris les modes en point relais ;
- création et capture d'un paiement PayPal ;
- administration par Identity avec rôle `Admin` ;
- sauvegarde et restauration du contenu, des médias et des justificatifs.

Le dépôt ne contient actuellement ni projet de tests automatisés ni migrations EF Core versionnées. La base est créée et complétée au démarrage.

## Fonctionnalités

### Site public

- accueil administrable, thème saisonnier et bandeaux d'annonce ;
- catalogue par gamme, fiches produits, variantes, promotions et stocks ;
- panier en session, commande invitée ou avec compte client ;
- retrait sur place, tournée locale, Colissimo et points relais ;
- paiement PayPal avec vérification serveur du montant et de la devise ;
- agenda, marchés, revendeurs, animations et réservations ;
- parrainage de ruches et prestations avec demandes de devis ;
- actualités, galerie, FAQ, pages éditables et formulaire de contact ;
- newsletter avec consentement et export CSV ;
- interface française et anglaise, choix de langue mémorisé ;
- mise en page responsive, images WebP en plusieurs tailles, navigation clavier et textes alternatifs.

### Administration

L'administration est disponible sur `/Admin`.

![Tableau de bord](docs/screenshots/admin-tableau-de-bord.png)

Le back-office permet notamment de :

- gérer les textes, pages, menus, logo, couleurs et bandeaux ;
- modifier les produits, formats, prix, promotions, gammes et stocks ;
- importer, recadrer, optimiser et publier les photos ;
- suivre les commandes, les réservations, les messages et les inscriptions ;
- gérer les comptes clients, les adresses et l'historique des commandes ;
- configurer la livraison, les zones, les tranches de poids et la livraison offerte ;
- créer des factures, suivre les recettes et dépenses et joindre des justificatifs ;
- générer des cartes promotionnelles et des QR codes ;
- consulter l'historique des modifications ;
- exporter puis restaurer une sauvegarde complète du site.

### Paiement, facturation et transporteurs

Depuis **Administration > Paiement et livraison** :

- activation du paiement PayPal ;
- choix sandbox ou mode réel ;
- renseignement des accès PayPal, Colissimo, Boxtal, Relais Colis ou contrats directs ;
- test des connexions ;
- informations de facturation, TVA, numérotation et mentions de pied de facture.

![Configuration du paiement, de la facturation et des transporteurs](docs/screenshots/configuration-paiement-livraison.png)

Les mots de passe et clés enregistrés depuis le back-office sont chiffrés avec ASP.NET Core Data Protection. Ils ne sont jamais réaffichés. Boxtal et Relais Colis peuvent aussi lire leurs accès depuis la configuration de l'hébergeur.

### Boutique et livraison

Depuis **Administration > Boutique en ligne** :

- activer ou suspendre les commandes en un clic ;
- activer les comptes clients et leur historique ;
- proposer retrait, colis, tournée locale ou points relais ;
- régler les prix, départements, poids, délais, jours de préparation et messages ;
- simuler le montant payé avant d'enregistrer les tarifs.

![Configuration de la boutique et des livraisons](docs/screenshots/configuration-boutique.png)

Les tarifs et l'éligibilité des modes sont recalculés côté serveur. Les stocks, prix des variantes, séances d'atelier et formules de parrainage sont également revérifiés lors de la commande.

## Technologies

- [.NET 10](https://dotnet.microsoft.com/)
- ASP.NET Core Razor Pages
- ASP.NET Core Identity
- Entity Framework Core
- SQLite pour le développement et la configuration actuelle
- SkiaSharp pour les images
- HtmlSanitizer pour le HTML saisi depuis l'administration
- TinyMCE, livré localement via LibMan
- QRCoder pour les QR codes
- PayPal Orders API v2
- Bootstrap et CSS/JavaScript dédiés au projet

## Prérequis

- SDK .NET 10
- Git
- Visual Studio 2022/2026, Visual Studio Code ou un terminal
- accès Internet lors de la première compilation pour restaurer TinyMCE via LibMan

Vérifiez les outils installés :

```powershell
dotnet --version
git --version
```

## Installation locale

Deux méthodes sont possibles. La méthode VS Code ci-dessous est recommandée pour une personne qui ne développe pas : elle guide toute l'installation, puis le site se lance avec une seule touche.

### Méthode recommandée : VS Code, pas à pas

#### 1. Installer les logiciels nécessaires

Installez une seule fois :

1. [Visual Studio Code](https://code.visualstudio.com/) ;
2. le [SDK .NET 10](https://dotnet.microsoft.com/download), en choisissant **SDK** et non uniquement **Runtime** ;
3. [Git pour Windows](https://git-scm.com/download/win).

Utilisez les options proposées par défaut, puis redémarrez l'ordinateur. Ouvrez ensuite VS Code.

#### 2. Vérifier les installations

Dans VS Code, ouvrez **Terminal > Nouveau terminal**, puis lancez :

```powershell
dotnet --version
git --version
```

Chaque commande doit afficher un numéro de version. Si `dotnet` ou `git` n'est pas reconnu, fermez et rouvrez VS Code ; si le message persiste, réinstallez l'outil concerné puis redémarrez Windows.

#### 3. Récupérer le projet depuis GitHub

Dans le terminal, choisissez le dossier qui accueillera le projet, par exemple `C:\Sites` :

```powershell
New-Item -ItemType Directory -Force C:\Sites
Set-Location C:\Sites
git clone https://github.com/GUYsBee/Site-GUYsBee.git
```

Vous pouvez aussi récupérer le projet depuis **Ctrl+Maj+P > Git: Clone**. Dans la zone qui s'affiche, collez l'adresse `https://github.com/GUYsBee/Site-GUYsBee.git`.

![VS Code : fenêtre Git Clone avec une adresse de dépôt](https://code.visualstudio.com/assets/docs/sourcecontrol/repos-remotes/github-clone.png)

Une nouvelle fenêtre de connexion GitHub peut apparaître si le dépôt est privé. Connectez-vous avec un compte autorisé à consulter le dépôt.

Dans VS Code, choisissez **Fichier > Ouvrir un dossier...**, puis ouvrez :

```text
C:\Sites\Site-GUYsBee
```

Cliquez sur **Oui, je fais confiance aux auteurs**. Le bon dossier est ouvert lorsque `GuysBee.slnx` et `README.md` apparaissent dans l'explorateur de gauche.

#### 4. Installer les extensions C#

En bas à droite, VS Code peut proposer d'installer les extensions recommandées. Cliquez sur **Installer**.

Sinon :

1. ouvrez l'onglet **Extensions** avec `Ctrl+Maj+X` ;
2. installez **C# Dev Kit** ;
3. installez **C#** s'il n'a pas été ajouté automatiquement ;
4. attendez la fin de l'installation avant de continuer.

#### 5. Autoriser le certificat HTTPS local

Dans le terminal de VS Code, exécutez :

```powershell
dotnet dev-certs https --trust
```

Windows peut demander une confirmation : acceptez-la. Cette opération n'est nécessaire qu'une seule fois par ordinateur.

#### 6. Démarrer le site

1. Appuyez sur `F5`, ou ouvrez **Exécuter > Démarrer le débogage**.
2. Si VS Code demande un profil, choisissez **GuysBee (https/http)**.
3. Lors du tout premier démarrage, attendez 1 à 2 minutes : les dépendances et l'éditeur visuel sont préparés.
4. Le navigateur s'ouvre automatiquement lorsque le site est prêt.

Avec ce profil VS Code :

- site : <https://localhost:7080>
- administration : <https://localhost:7080/Admin>

En développement, connectez-vous à l'administration avec :

| Identifiant | Mot de passe |
|---|---|
| `admin@guysbee.local` | `guy` |

Pour arrêter le site, cliquez sur le carré rouge dans VS Code ou appuyez sur `Maj+F5`. Pour le redémarrer, rouvrez le dossier du projet puis appuyez de nouveau sur `F5`.

> La première compilation nécessite Internet pour restaurer TinyMCE. Les démarrages suivants n'en ont besoin que si une bibliothèque doit être téléchargée de nouveau.

### Alternative : démarrage depuis le terminal

Cette méthode est destinée aux personnes qui préfèrent la ligne de commande :

```powershell
git clone https://github.com/GUYsBee/Site-GUYsBee.git
Set-Location Site-GUYsBee
dotnet restore
dotnet dev-certs https --trust
Set-Location GuysBee
dotnet run --launch-profile https
```

Le profil `https` défini dans le projet utilise :

- site : <https://localhost:7160>
- administration : <https://localhost:7160/Admin>

Arrêtez le processus avec `Ctrl+C`.

### Mettre à jour le projet

Dans VS Code, avant de récupérer une mise à jour :

1. arrêtez le site avec `Maj+F5` ;
2. ouvrez **Contrôle de code source** avec `Ctrl+Maj+G` ;
3. vérifiez que vos modifications locales ont été enregistrées ou mises de côté ;
4. lancez **Récupérer**, puis **Extraire/Tirer** dans le contrôle de code source.

Le nom de la branche ouverte apparaît en bas à gauche. Pour ce dépôt, vérifiez que la branche courante est `main` avant de relancer le site.

![VS Code : branche courante dans la barre d'état et dans le contrôle de code source](https://code.visualstudio.com/assets/docs/sourcecontrol/branches-worktrees/current-branch.png)

Depuis le terminal :

```powershell
git status
git branch --show-current
git pull --ff-only
```

La commande `--ff-only` refuse une mise à jour qui nécessiterait une fusion. Dans ce cas, ne forcez pas la commande : vérifiez d'abord les modifications locales.

> Captures issues de la documentation officielle de Visual Studio Code. Les noms de comptes, dossiers ou branches visibles sur ces exemples peuvent différer du projet GUY's Bee.

### Un problème ?

| Ce que vous voyez | Action recommandée |
|---|---|
| `dotnet` n'est pas reconnu | Installez le SDK .NET 10, puis redémarrez VS Code ou l'ordinateur. |
| `git` n'est pas reconnu | Installez Git pour Windows, puis rouvrez VS Code. |
| F5 propose d'installer C# Dev Kit | Installez l'extension et attendez la fin de son initialisation. |
| Le navigateur affiche une alerte HTTPS | Lancez `dotnet dev-certs https --trust`, puis fermez et rouvrez le navigateur. |
| `Address already in use` ou « port déjà utilisé » | Arrêtez l'autre instance avec `Maj+F5` ou `Ctrl+C`, puis relancez le site. |
| L'éditeur de texte ne s'affiche pas | Vérifiez Internet, exécutez **Terminal > Exécuter la tâche > build**, puis relancez. |
| Le terminal affiche une erreur de compilation | Copiez le premier bloc d'erreur et vérifiez le SDK avec `dotnet --version`. |
| Les textes ou photos ont disparu | Vérifiez que le bon dossier est ouvert et que la base SQLite locale n'a pas été supprimée. Les données et médias locaux ne sont pas récupérés par Git. |

Pour demander de l'aide, copiez le premier message d'erreur rouge du terminal et joignez une capture d'écran.

## Première initialisation

Au premier démarrage, l'application :

1. crée la base SQLite `guysbee.db` ;
2. crée le schéma et applique les compléments historiques nécessaires ;
3. insère les données de démonstration et le contenu initial ;
4. crée le rôle `Admin` ;
5. crée le premier administrateur.

En développement, le compte préconfiguré est :

| Identifiant | Mot de passe |
|---|---|
| `admin@guysbee.local` | `guy` |

Ces identifiants sont destinés **uniquement au développement local**. Changez le mot de passe dès l'ouverture du site dans `/Admin/MotDePasse`.

En production, le premier démarrage échoue volontairement si aucun administrateur n'existe encore et si
`Admin:Password` n'est pas configuré. Aucun mot de passe généré n'est enregistré dans les journaux.

## Configuration

### Administrateur initial

Ne placez pas un mot de passe de production dans un fichier versionné. Utilisez les User Secrets en local :

```powershell
cd GuysBee
dotnet user-secrets set "Admin:Email" "administrateur@exemple.fr"
dotnet user-secrets set "Admin:Password" "UnMotDePasseLongEtUnique!"
cd ..
```

Sur l'hébergeur, utilisez les variables d'environnement :

```text
Admin__Email
Admin__Password
```

### Base de données

La chaîne par défaut est :

```text
Data Source=guysbee.db
```

Elle peut être remplacée en local avec les User Secrets ou avec `ConnectionStrings__Default` en production.

La base SQLite, les journaux, les médias générés, les justificatifs et les secrets ne sont pas versionnés.

### Transporteurs

PayPal, Colissimo, les contrats directs et les paramètres de facturation se configurent principalement dans `/Admin/Integrations`.

Boxtal et Relais Colis acceptent également une configuration de repli :

```text
Boxtal__AccessKey
Boxtal__SecretKey
Boxtal__UseSandbox
RelaisColis__MappingKey
RelaisColis__StoreCode
```

Les valeurs enregistrées depuis l'administration sont prioritaires sur ces variables. Effacer les valeurs dans le back-office permet de revenir à la configuration externe.

> Ne journalisez jamais les URL sortantes vers Relais Colis : l'API impose la clé dans la chaîne de requête.

## Données persistantes et sauvegardes

Conservez entre les déploiements :

- la base SQLite ;
- `GuysBee/wwwroot/media/` ;
- `GuysBee/wwwroot/fonts/custom/` ;
- `GuysBee/App_Data/justificatifs/` ;
- le trousseau de clés Data Protection ;
- les secrets de l'environnement d'hébergement.

L'export disponible dans **Administration > Sauvegarde du site** inclut :

- les données métier ;
- les textes et réglages, y compris les identifiants chiffrés ;
- les photos et polices personnalisées ;
- les justificatifs comptables.

La restauration remplace les données métier du site tout en conservant les comptes Identity. **Une archive de sauvegarde contient des données clients sensibles et doit être protégée comme telle.**

## Médias

Les images sources peuvent être placées dans `GuysBee/posts/`. Ce dossier n'est ni publié ni versionné. Depuis `/Admin/Photos`, elles peuvent être :

- importées en brouillon ;
- recadrées ;
- converties automatiquement en WebP ;
- générées en 480, 800 et 1 200 pixels de large ;
- dédoublonnées et publiées.

Les médias déjà optimisés sont écrits dans `GuysBee/wwwroot/media/`.

## Production

Avant une mise en ligne, vérifiez au minimum :

1. `ASPNETCORE_ENVIRONMENT=Production` ;
2. une connexion HTTPS valable ;
3. un compte administrateur avec un mot de passe fort ;
4. un stockage persistant pour la base, les médias et les justificatifs ;
5. un trousseau Data Protection partagé/persistant ;
6. les informations de facturation, CGV, mentions légales et confidentialité ;
7. le test PayPal en sandbox, puis les identifiants live uniquement après validation ;
8. les connexions de transporteurs et les tarifs sur plusieurs poids/codes postaux ;
9. une sauvegarde exportée puis restaurée sur une installation de test ;
10. la protection des journaux et de la base de données contenant les données clients.

Sans stockage durable de clés Data Protection, les secrets chiffrés enregistrés dans la base ne pourront plus être lus après certains redéploiements.

### Limites actuelles

L'application est fonctionnelle, mais les points suivants restent à planifier avant une exploitation complète :

- aucune migration EF Core versionnée : l'initialisation utilise `EnsureCreated` et des `ALTER TABLE` ciblés ;
- aucune suite de tests automatisés ;
- pas d'envoi SMTP/Brevo automatique des e-mails de commande ou des newsletters ;
- pas de génération d'étiquettes ni d'envois transporteurs depuis le site ;
- pas de sitemap XML, fichier `robots.txt` ni JSON-LD LocalBusiness/Product complet ; les méta, Open Graph, balises `hreflang` et données FAQ sont présentes ;
- pas de bandeau de gestion du consentement des cookies analytiques ; seuls des cookies essentiels sont utilisés actuellement ;
- le paiement PayPal doit être testé en sandbox avec de vraies données de commande avant passage en live.

## Structure

```text
GuysBee/
├── Areas/Admin/         Pages Razor de l'administration
├── Data/                DbContext, entités et données initiales
├── Pages/               Pages publiques, panier et commande
├── Services/            Médias, boutique, livraison, facturation et sauvegarde
├── wwwroot/             CSS, JavaScript et ressources publiques
└── libman.json          Restauration de TinyMCE
Content/                 Documents éditoriaux et d'analyse
docs/screenshots/        Captures utilisées dans ce README
presentation/            Présentation HTML hors de l'application publiée
```

## Commandes utiles

```powershell
# Compilation
dotnet build GuysBee/GuysBee.csproj

# Démarrage avec rechargement
dotnet watch --project GuysBee/GuysBee.csproj run

# Publication
dotnet publish GuysBee/GuysBee.csproj -c Release -o .\publish
```

## Contribution

- Razor Pages uniquement ;
- CSS additif avec classes dédiées, sans style inline ;
- aucun secret dans le dépôt ;
- préserver les identifiants et classes CSS existants ;
- textes en français, avec traduction anglaise lorsqu'elle existe ;
- images WebP, chargement différé et texte alternatif obligatoire.

## Licence

Projet privé de GUY's Bee. Tous droits réservés. Les photos, textes et éléments de marque appartiennent à leur propriétaire.
