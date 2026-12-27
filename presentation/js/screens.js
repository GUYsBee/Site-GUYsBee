/* Inventaire du back-office, relevé écran par écran sur l'application. */
(function () {
  'use strict';

  const v = (img, label, sections, actions, fields, extra) =>
    Object.assign({ img, label, sections: sections || [], actions: actions || [], fields: fields || [] }, extra);
  const popup = (img, label, sections, actions, fields) =>
    v(img, label, sections, actions, fields, { popup: true });
  const s = (id, label, desc, views) => ({ id, label, desc, views });

  window.GB_GROUPS = [
    {
      id: 'porte', label: 'Porte d’entrée', screens: [
        s('login', 'Connexion', 'Un accès privé et sécurisé. Après 5 essais ratés, le compte se verrouille pendant 10 minutes.', [
          v('login', 'Connexion', ['Formulaire de connexion'], ['Se connecter', 'Choix FR / EN'], ['Adresse e-mail', 'Mot de passe'], { noFull: true })
        ])
      ]
    },
    {
      id: 'quotidien', label: 'Au quotidien', screens: [
        s('dashboard', 'Tableau de bord', 'Tout ce qui demande votre attention, dès l’arrivée : commandes, messages, photos, ruptures de stock.', [
          v('dashboard', 'Vue d’ensemble',
            ['À traiter', 'Actions rapides', 'Faire vivre le site', 'Le conseil du mois', 'À soigner', 'Dernières commandes', 'Derniers messages', 'Pour bien démarrer (10 étapes)', 'État de la boutique'],
            ['Voir les actions rapides', 'Ajouter des photos', 'Modifier un prix ou un stock', 'Modifier un texte', 'Afficher une annonce', 'Écrire une actualité', 'Toutes les commandes', 'Tous les messages'],
            ['4 compteurs cliquables'])
        ]),
        s('commandes', 'Commandes', 'Suivre chaque commande, du paiement à l’envoi, avec son numéro de suivi.', [
          v('commandes', 'Liste des commandes', ['Filtre par statut', 'Fiche commande', 'Détail de la commande'], ['Filtrer', 'Enregistrer'], ['Statut', 'Numéro de suivi'])
        ]),
        s('messages', 'Messages reçus', 'Les demandes envoyées depuis le formulaire de contact, lues ou non lues.', [
          v('messages', 'Boîte de réception', ['Liste des messages', 'Repère « Nouveau »', 'Contenu du message'], ['Marquer comme lu', 'Archiver', 'Supprimer'], [])
        ]),
        s('idee', 'Idée nouvelle', 'Dix idées prêtes à activer, avec une maquette qui montre le résultat avant de publier.', [
          v('idee', 'Les idées', ['Liste des 10 idées', 'Ce que ça change sur votre site', 'Texte affiché', 'Repères de dégustation (6 miels)', 'Version anglaise'],
            ['Choisir une idée', 'Voir un exemple rempli', 'Voir avec ma saisie', 'Enregistrer cette idée'],
            ['Afficher cette idée sur le site', 'Titre affiché', 'Texte de présentation', 'Produit', 'Intensité', 'Texture', 'Notes dominantes', 'Idée de dégustation']),
          v('idee-detail', 'Détail d’une idée', ['Ce que ça change sur votre site', 'Réglages de l’idée'], ['Voir un exemple rempli', 'Voir avec ma saisie', 'Enregistrer cette idée'], ['Titre en anglais', 'Texte en anglais'])
        ])
      ]
    },
    {
      id: 'carte', label: 'Génération carte GUY’s Bee', screens: [
        s('carte', 'Carte à partager', 'Fabriquer en un clic une belle image des produits et des prix pour Instagram, Facebook ou WhatsApp.', [
          v('carte', 'Créateur d’image', ['Format', 'Textes de l’image', 'QR code', 'Produits et prix', 'Animations au rucher', 'Prestations', 'Parrainage de ruche', 'Aperçu'],
            ['Télécharger l’image', 'Partager…'],
            ['Portrait, carré ou story', 'Titre', 'Phrase d’accroche', 'Message du bas', 'Pour vous contacter', 'Vos réseaux', 'Photo d’accueil en fond', 'Ajouter un QR code', 'Page ouverte par le QR code', 'Texte sous le QR code', 'Lignes à afficher'])
        ])
      ]
    },
    {
      id: 'avant', label: 'Mettre en avant', screens: [
        s('mises', 'Cartes à la une', 'Les grandes cartes de l’accueil : parrainage, visites, mariages et fêtes.', [
          v('mises', 'Les cartes', ['Parrainez une ruche', 'Visitez le rucher', 'Mariages, baptêmes et fêtes'], ['+ Ajouter une carte', 'Modifier la carte', '↑ Monter', '↓ Descendre', 'Supprimer'], []),
          popup('mises-popup', 'Fenêtre « Modifier »', ['Photo', 'Version anglaise'], ['Fermer', 'Enregistrer'], ['Visible sur le site', 'Titre', 'Une ou deux phrases', 'Texte du bouton', 'Page ouverte', 'Nouvelle photo'])
        ]),
        s('annonce', 'Bandeaux et saisons', 'Une annonce en haut du site, programmée, et un calendrier de saisons qui revient chaque année.', [
          v('annonce', 'Annonce et calendrier', ['Annonce', 'Quand l’afficher ?', 'Bouton, couleur et options', 'Calendrier des saisons', 'Version anglaise'],
            ['Enregistrer l’annonce', '+ Ajouter une période', 'Modifier', 'Supprimer'],
            ['Afficher l’annonce', 'Titre', 'Message', 'À partir du', 'Jusqu’au', 'Lien et texte du bouton', 'Présentation', 'Couleur', 'Pages concernées', 'Fermeture par le visiteur', 'Délai avant affichage']),
          popup('annonce-popup', 'Modifier une saison', ['Période'], ['Fermer', 'Enregistrer'], ['Actif chaque année', 'Jour et mois de début', 'Jour et mois de fin', 'Message'])
        ]),
        s('actualites', 'Actualités', 'Raconter la vie du rucher avec un éditeur simple, comme un traitement de texte.', [
          v('actualites', 'Les actualités', ['Liste des nouvelles', 'Fenêtre « Écrire / modifier »', 'Les 3 plus récentes sur l’accueil'], ['+ Écrire une nouvelle', 'Écrire / modifier', 'Voir', 'Supprimer'],
            ['Publier sur le site', 'Titre', 'Résumé', 'Texte', 'Date (future = programmée)', 'Version anglaise'])
        ]),
        s('avis', 'Avis clients', 'Les mots des clients, publiés seulement avec leur accord. Le bloc reste masqué tant qu’il est vide.', [
          v('avis', 'Les avis', ['+ Ajouter un avis', 'Traduction anglaise'], ['Ajouter l’avis', 'Modifier'],
            ['Prénom et initiale', 'Où ?', 'Son avis, avec ses mots', 'Produit concerné', 'Accord du client', 'Visible sur le site'])
        ]),
        s('faq', 'Questions fréquentes', 'Les réponses aux questions qui reviennent toujours, dans l’ordre qui vous convient.', [
          v('faq', 'Les questions', ['Mon miel est devenu dur ?', 'Conservation', 'Expédition', 'Points de vente', 'Petits pots', 'Parrainage', 'Jeunes enfants'],
            ['+ Ajouter une question', 'Modifier', '↑', '↓', 'Supprimer'], []),
          popup('faq-popup', 'Fenêtre « Modifier »', ['Version anglaise'], ['Fermer', 'Enregistrer'], ['Visible sur le site', 'Question', 'Réponse'])
        ])
      ]
    },
    {
      id: 'boutique', label: 'Boutique et clients', screens: [
        s('miels', 'Produits, prix et stocks', 'Changer un prix ou un stock directement dans la liste, puis un seul bouton pour tout enregistrer.', [
          v('miels', 'Mes produits', ['Onglets « Mes produits » / « Gammes »', 'Miel de printemps', 'Miel d’acacia', 'Miel de montagne', 'Miel de fleurs sauvages', 'Badges visible / rupture'],
            ['+ Ajouter un produit', 'Modifier la fiche', 'Enregistrer les prix et les stocks'], ['Prix (€) par pot', 'Stock par pot']),
          v('miels-nouveau', 'Ajouter un produit', ['L’essentiel seulement, produit créé masqué'], ['Annuler', 'Créer le produit'],
            ['Nom du produit', 'Gamme (rayon)', 'Description courte', 'Format', 'Prix (€)', 'En stock', 'Poids du colis (g)']),
          v('miels-edit', 'Fiche produit', ['L’essentiel', 'Photo du produit', 'Pots, prix et stocks', 'Textes de la fiche', 'Version anglaise'],
            ['Choisir une autre photo', '+ Ajouter un autre format', 'Retour à la liste', 'Enregistrer'],
            ['Visible sur le site', 'Nom', 'Gamme', 'Étiquette sur la photo', 'Description courte', 'Format', 'Prix', 'Stock', 'Poids', 'En vente', 'Origine florale', 'Description détaillée', 'Dégustation']),
          v('miels-gammes', 'Gammes (rayons)', ['Nos miels', 'Idées cadeaux', '+ Nouvelle gamme'],
            ['Ajouter la gamme', 'Modifier la gamme', '↑ Monter', '↓ Descendre', 'Ajouter au menu', 'Supprimer'], ['Nom', 'Introduction', 'Libellé du menu']),
          popup('miels-gammes-popup', 'Modifier une gamme', ['La gamme', 'Textes anglais'], ['Fermer', 'Enregistrer la gamme'], ['Nom (obligatoire)', 'Introduction', 'Libellé du menu'])
        ]),
        s('promotions', 'Promotions', 'Un prix barré par pot, avec dates et seuil de stock qui arrête l’offre tout seul.', [
          v('promotions', 'Les offres', ['Les offres', '+ Nouvelle offre', 'Titre et texte de la page « Promotions »'], ['Créer l’offre', 'Modifier l’offre', 'Enregistrer'],
            ['Pot concerné', 'Prix réduit', 'Début', 'Fin', 'Arrêter quand il reste…', 'Étiquette', 'Titre', 'Introduction'])
        ]),
        s('newsletter', 'Newsletter', 'Inscriptions avec accord explicite, et export de la liste pour votre service d’envoi.', [
          v('newsletter', 'Inscrits', ['Inscrits', 'Désinscrits', 'Formulaire d’inscription', 'Version anglaise'], ['Télécharger la liste (CSV)', 'Supprimer', 'Enregistrer'],
            ['Proposer l’inscription', 'Titre', 'Phrase d’invitation'])
        ]),
        s('boutique', 'Boutique en ligne', 'Ouvrir ou fermer la vente, et régler les modes de livraison et leurs tarifs.', [
          v('boutique', 'Commande et livraison',
            ['Commande et comptes clients', 'Retrait sur place', 'Colissimo à domicile', 'Tournée locale', 'Point relais', 'Mondial Relay', 'Ajouter un point relais'],
            ['Activer un mode', 'Enregistrer', 'Ajouter le mode de livraison'],
            ['Commande en ligne', 'Comptes clients', 'Suivi des commandes', 'Nom affiché', 'Message au client', 'Livraison offerte dès', 'Jours de préparation', 'Tarifs par tranche de poids', 'Délais mini / maxi'])
        ]),
        s('integrations', 'Paiement et livraison', 'PayPal, facturation et transporteurs, chacun avec son état en clair : « À compléter », « Actif »…', [
          v('integrations', 'Réglages', ['Paiement PayPal', 'Facturation', 'Colissimo et points relais', 'Expédition', 'Boxtal', 'Relais Colis', 'Contrats transporteur directs'],
            ['Enregistrer', 'Enregistrer et tester la connexion', 'Enregistrer les accès Boxtal', 'Enregistrer les accès Relais Colis'],
            ['Essai ou vrais paiements', 'Client ID', 'Clé secrète', 'Monnaie', 'Vendeur', 'SIRET', 'TVA', 'Numéro de facture', 'Poids d’emballage', 'Signature', 'Assurance']),
          v('contrats', 'Contrats directs', ['Mondial Relay', 'Chronopost Relais 13', 'Shop2Shop', 'Colissimo Point Retrait'],
            ['Enregistrer le contrat', 'Tester la recherche de relais'],
            ['Code enseigne et clé privée', 'Numéro de compte et code produit', 'Clé API Colissimo', 'Code postal de test'])
        ]),
        s('clients', 'Comptes clients', 'Retrouver un client, le bloquer ou supprimer son compte.', [
          v('clients', 'Les comptes', ['État des inscriptions', 'Liste des comptes'], ['Gérer les inscriptions', 'Rechercher', 'Bloquer', 'Supprimer'], ['Nom ou e-mail'])
        ]),
        s('inscriptions', 'Inscriptions', 'Ouvrir ou fermer la création de comptes, d’un seul geste.', [
          v('inscriptions', 'Ouverture des comptes', ['État actuel'], ['Fermer / ouvrir les inscriptions'], [])
        ])
      ]
    },
    {
      id: 'pages', label: 'Pages et photos', screens: [
        s('accueil', 'Page d’accueil', 'L’accueil se construit par blocs que l’on déplace, masque ou complète.', [
          v('accueil', 'Les blocs', ['Bandeau d’accueil', 'Cartes à la une', 'Offre du moment', 'Nos produits', 'Marchés de la semaine', 'Le mois à la ruche', 'Avis clients', 'Actualités', 'L’équipe'],
            ['Voir la page d’accueil', 'Ajouter un bloc', '+ Bloc produits', '+ Bloc texte', '↑', '↓', 'Modifier le bloc', 'Supprimer'], []),
          popup('accueil-popup', 'Modifier un bloc', ['Ce que voient vos visiteurs', 'Textes anglais'], ['Fermer', 'Enregistrer'],
            ['Titre', 'Sous-titre', 'Texte du bouton', 'Lien du bouton', 'Afficher ce bloc', 'Gamme affichée'])
        ]),
        s('equipe', 'L’équipe', 'Les visages de l’exploitation, avec leur rôle. Rien ne s’affiche tant que la liste est vide.', [
          v('equipe', 'Les personnes', ['Les personnes', 'Fenêtre « Modifier la fiche »'], ['+ Ajouter une personne', 'Modifier la fiche', '↑ Monter', '↓ Descendre', 'Supprimer'],
            ['Visible sur le site', 'Prénom (et nom)', 'Rôle', 'Quelques mots', 'Photo', 'Retirer la photo'])
        ]),
        s('textes', 'Textes et logo', 'Tous les textes du site, leur traduction, le logo et les polices.', [
          v('textes', 'Pages et polices', ['Pages et traductions', 'Logo et polices', 'Polices du site', 'Importer une police'],
            ['Modifier', 'Modifier le logo et son texte', 'Enregistrer les polices', 'Importer', 'Supprimer'],
            ['Police du logo', 'Police des titres', 'Police du texte', 'Fichier de police']),
          v('textes-edit', 'Modifier une page', ['Français', 'English', 'Photo et publication', 'Éditeur visuel'],
            ['Enregistrer', 'Annuler', 'Voir la page sur le site'],
            ['Titre', 'Résumé pour Google', 'Contenu', 'Photo d’en-tête', 'Page publiée']),
          v('textes-logo', 'Logo et nom', ['Logo', 'Texte à côté du logo'], ['Enregistrer', 'Annuler', 'Revenir au logo d’origine'], ['Image du logo', 'Texte', 'Police', 'Mise en forme'])
        ]),
        s('gestionnaire', 'Gestionnaire photo', 'Une galerie visuelle pour ajouter, classer, masquer et mettre en avant les photos.', [
          v('gestionnaire', 'La galerie', ['Ajout de photos', 'Recherche et thèmes', 'Grille de vignettes'], ['Envoyer', 'Filtrer', '← →', 'Masquer', '★ Mettre en avant', 'Modifier'],
            ['Fichiers JPG, PNG, WebP', 'Taille', 'Rechercher', 'Thème']),
          popup('gestionnaire-popup', 'Modifier une photo', ['Aperçu', 'Version anglaise'], ['Télécharger', 'Supprimer', 'Fermer', 'Enregistrer'], ['Légende', 'Description pour les malvoyants', 'Thème', 'Saison'])
        ]),
        s('photos', 'Liste et import des photos', 'Import, carrousel de l’accueil et actions sur plusieurs photos à la fois.', [
          v('photos', 'Ajouter et ranger', ['Ajouter des photos', 'Importer les photos fournies', 'Carrousel de l’accueil', 'Agir sur plusieurs photos', 'Filtres : Toutes, Brouillons, Publiées, Masquées, Sans description'],
            ['Envoyer', 'Importer', 'Publier les brouillons', 'Classer', 'Publier', 'Masquer', 'Remettre en brouillon', 'Supprimer', 'Ajouter au carrousel', 'Retirer'],
            ['Choisir des photos', 'Taille', 'Tout sélectionner', 'Thème', 'Saison']),
          popup('photos-popup', 'Modifier une photo', ['Version anglaise'], ['Télécharger', 'Supprimer', 'Fermer', 'Enregistrer'],
            ['Légende', 'Description pour les malvoyants', 'État', 'Thème', 'Saison', 'Carrousel de l’accueil'])
        ]),
        s('navigation', 'Menu du site', 'Choisir ce que les visiteurs voient en haut et en bas du site, et dans quel ordre.', [
          v('navigation', 'Les liens', ['Menu principal', 'Nos produits', 'Vivre la ruche', 'Découvrir', 'Bas de page'],
            ['+ Ajouter un lien', '▲ ▼', 'Modifier', 'Supprimer ce lien'], ['Texte du lien', 'Page ouverte', 'Placé dans', 'Afficher le lien']),
          popup('navigation-popup', 'Modifier un lien', ['Version anglaise'], ['Fermer', 'Enregistrer'], ['Texte dans le menu', 'Page ouverte (liste)', 'Afficher ce lien'])
        ])
      ]
    },
    {
      id: 'activites', label: 'Activités et points de vente', screens: [
        s('marches', 'Agenda des marchés', 'Les jours de marché, avec photo, horaires et emplacement sur la carte.', [
          v('marches', 'L’agenda', ['Ajouter un rendez-vous', 'Jours de la semaine', 'Monplaisir, Val d’Oingt, Tête d’Or, Givry, Autun, Montgolfier, Chagny'],
            ['Placer sur la carte', 'Semaine', 'Week-end', 'Tous les jours', 'Effacer', 'Ajouter', 'Modifier', 'Supprimer'],
            ['Titre', 'Lun à Dim', 'Horaires', 'Lieu', 'Lien Google Maps', 'Photo', 'Précisions']),
          popup('marches-popup', 'Modifier un rendez-vous', ['Rendez-vous'], ['Fermer', 'Enregistrer', 'Supprimer'], ['Titre', 'Horaires', 'Lieu', 'Photo', 'Supprimer la photo'])
        ]),
        s('revendeurs', 'Lieux de revente', 'Les commerces partenaires, affichés sur la page « Où nous trouver ».', [
          v('revendeurs', 'Les commerces', ['Nouveau lieu', 'Liste des lieux'], ['Placer sur la carte', 'Ajouter', 'Modifier', 'Supprimer'],
            ['Nom', 'Adresse', 'Code postal', 'Ville', 'Horaires', 'Téléphone', 'Lien Google Maps', 'Photo', 'Visible']),
          popup('revendeurs-popup', 'Modifier un lieu', ['Version anglaise'], ['Fermer', 'Enregistrer'], ['Nom', 'Adresse', 'Horaires', 'Photo', 'Visible sur le site'])
        ]),
        s('trouver', 'Page « Où nous trouver »', 'Choisir la mise en page : liste, cartes ou compact, et la place de la carte.', [
          v('trouver', 'Mise en page', ['Plan de la page', 'Présentation des lieux', 'Position de la carte'],
            ['↑ Marchés en premier', '↓ Commerces en premier', 'Enregistrer', 'Voir la page'],
            ['Liste / Cartes / Compact', 'Carte au-dessus, à côté, en dessous', 'Afficher la carte', 'Recherche rapide', 'Photos', 'Titres des sections'])
        ]),
        s('animations', 'Animations et inscriptions', 'Visites du rucher et présentations, avec créneaux datés et places réservées.', [
          v('animations', 'Animations', ['Bandeau d’en-tête', 'Les animations', 'Visite au rucher', 'Présentation en groupe', 'Calendrier et remplissage'],
            ['Voir la page', 'Enregistrer le bandeau', '+ Ajouter une animation', 'Modifier', 'Ajouter un créneau', 'Masquer', 'Supprimer'],
            ['Titres et bouton', 'Photo', 'Date et heure', 'Durée', 'Places', 'Précision pour la date']),
          popup('animations-popup', 'Modifier une animation', ['L’animation', 'Version anglaise'], ['Fermer', 'Enregistrer l’animation', 'Supprimer l’animation'],
            ['Nom', 'Description', 'Tarif par personne', 'Conditions pratiques', 'À faire en famille', 'Visible'])
        ]),
        s('prestations', 'Prestations', 'Animations, événements, petits pots pour mariages : vos offres, et la page qui les présente.', [
          v('prestations', 'Mes prestations', ['Animations', 'Événements', 'Mariages, baptêmes et fêtes', 'En-tête et introduction'],
            ['+ Ajouter une prestation', 'Modifier', '↑ Monter', '↓ Descendre', 'Supprimer', 'Enregistrer la présentation'],
            ['Page visible', 'Titre', 'Accroche', 'Bouton', 'Introduction', 'Grande photo']),
          popup('prestations-popup', 'Modifier une prestation', ['Version anglaise'], ['Fermer', 'Enregistrer'], ['Visible sur le site', 'Titre', 'Description', 'Tarif ou précision', 'Photo'])
        ]),
        s('parrainage', 'Parrainage de ruches', 'Trois formules à offrir : la butineuse, la travailleuse et la gardienne.', [
          v('parrainage', 'Les formules', ['Bandeau d’en-tête', 'Boutique et paiement', 'La butineuse', 'La travailleuse', 'La gardienne'],
            ['Enregistrer le bandeau', 'Gérer la boutique', 'Configurer PayPal', 'Modifier la formule'], ['Titres', 'Phrase', 'Bouton']),
          popup('parrainage-popup', 'Modifier une formule', ['La formule', 'Version anglaise'], ['Fermer', 'Enregistrer cette formule'],
            ['Photo', 'Prix pour 12 mois', 'Nom', 'Phrase courte', 'Description', 'Contreparties', 'Mettre en avant', 'Proposer au panier', 'Afficher'])
        ]),
        s('calendrier', 'Calendrier de la ruche', 'Mois par mois : ce que font les abeilles et ce que fait l’apiculteur.', [
          v('calendrier', 'Les 12 mois', ['Janvier à décembre', 'Mois en cours'], ['Modifier le mois'], []),
          popup('calendrier-popup', 'Modifier un mois', ['Version anglaise'], ['Fermer', 'Enregistrer'], ['Photo du mois', 'Titre', 'Les abeilles', 'L’apiculteur', 'Visible'])
        ])
      ]
    },
    {
      id: 'reglages', label: 'Réglages et sécurité', screens: [
        s('reglages', 'Coordonnées et réglages', 'Téléphone, e-mail, ville et réseaux sociaux, repris partout sur le site.', [
          v('reglages', 'Coordonnées', ['Bandeau d’annonce', 'Contact', 'Réseaux sociaux'], ['Enregistrer'],
            ['Téléphone', 'E-mail', 'Code postal', 'Ville', 'Instagram', 'Facebook'])
        ]),
        s('historique', 'Historique', 'Les évolutions du site et le journal de chaque modification.', [
          v('historique', 'Évolutions', ['10 versions', '43 évolutions', 'Frise chronologique'], ['Filtrer'], ['Domaine']),
          v('journal', 'Journal des modifications', ['Qui, quoi, quand'], ['Filtrer'], ['Recherche dans le journal'])
        ]),
        s('sauvegarde', 'Sauvegarde du site', 'Télécharger tout le site dans un fichier, et le restaurer en cas de besoin.', [
          v('sauvegarde', 'Sauvegarde', ['Exporter le site', 'Restaurer une sauvegarde', 'Date de dernière sauvegarde'], ['Télécharger la sauvegarde', 'Restaurer'],
            ['Fichier .zip', 'Confirmation de remplacement'])
        ]),
        s('motdepasse', 'Mot de passe', 'Changer son mot de passe ; une petite phrase facile à retenir convient très bien.', [
          v('motdepasse', 'Changer le mot de passe', ['Sécurité du compte'], ['Changer le mot de passe'], ['Mot de passe actuel', 'Nouveau', 'Confirmation'])
        ])
      ]
    }
  ];

  window.GB_SITE = [
    ['site-accueil', 'Accueil', 'Un diaporama, les miels et la vie de la ruche.'],
    ['site-produits', 'Nos produits', 'Les gammes et leurs pots, prêts à commander.'],
    ['site-galerie', 'Galerie', 'Les photos du rucher au fil des saisons.'],
    ['site-trouver', 'Où nous trouver', 'Marchés et commerces, avec la carte.'],
    ['site-animations', 'Animations', 'Visiter le rucher en famille ou en groupe.'],
    ['site-parrainage', 'Parrainage', 'Offrir une ruche à son nom.'],
    ['site-calendrier', 'La ruche au fil des saisons', 'Mois après mois, la vie des abeilles.'],
    ['site-panier', 'Panier', 'La commande en quelques étapes.'],
    ['site-contact', 'Contact', 'Écrire à l’apiculteur.']
  ];

  window.GB_IDEAS = [
    ['Quel miel choisir ?', 'Fiches miel et catalogue', true, 'Un comparatif : intensité, texture, notes et accords.'],
    ['Par où commencer ?', 'Accueil', false, 'Des raccourcis clairs pour les nouveaux visiteurs.'],
    ['Le miel de cette récolte', 'Accueil', false, 'La dernière récolte mise à l’honneur.'],
    ['Un cadeau pour chaque occasion', 'Idées cadeaux', false, 'Des coffrets classés par occasion.'],
    ['Au prochain marché', 'Où nous trouver', true, 'Le prochain rendez-vous, calculé depuis l’agenda.'],
    ['Ce que la personne recevra', 'Parrainage', false, 'Le contenu du cadeau, expliqué simplement.'],
    ['Des petits pots pour vos invités', 'Prestations', false, 'Une demande de devis pour mariages et baptêmes.'],
    ['Ma première visite au rucher', 'Animations', false, 'Rassurer avant de venir : tenue, âge, durée.'],
    ['La lettre du rucher', 'Newsletter', false, 'Présenter la newsletter avec plus de chaleur.'],
    ['QR codes pour pots et cartes', 'À imprimer', false, 'Un code par produit, prêt à coller sur les pots.']
  ];

  window.GB_STORIES = [
    {
      label: 'Une commande arrive',
      steps: [
        ['dashboard', 'Le tableau de bord la signale', 'Le compteur « Commandes à préparer » s’allume.'],
        ['commandes', 'Préparer le colis', 'Ouvrir le détail, mettre les pots en carton.'],
        ['commandes', 'Expédier', 'Saisir le numéro de suivi et changer le statut.'],
        ['miels', 'Vérifier le stock', 'Ajuster les pots restants, puis enregistrer.']
      ]
    },
    {
      label: 'Une nouvelle récolte',
      steps: [
        ['photos', 'Ajouter les photos', 'Depuis le téléphone, elles sont optimisées toutes seules.'],
        ['miels', 'Mettre à jour prix et stock', 'Directement dans la liste.'],
        ['annonce', 'Afficher une annonce', '« La récolte de printemps est arrivée ! »'],
        ['carte', 'Partager sur les réseaux', 'Une image prête à publier, avec les prix.']
      ]
    },
    {
      label: 'Un marché à annoncer',
      steps: [
        ['marches', 'Ajouter le rendez-vous', 'Cocher les jours, indiquer les horaires.'],
        ['trouver', 'Choisir la présentation', 'Liste, cartes ou version compacte.'],
        ['actualites', 'Écrire une nouvelle', 'Quelques lignes et une photo.'],
        ['idee', 'Activer « Au prochain marché »', 'Le site met à jour la date tout seul.']
      ]
    }
  ];

  window.GB_ANATOMY = [
    {
      label: 'Le tableau de bord', img: 'dashboard', spots: [
        [16.4, 3.9, 'Identité', 'Un seul clic sur le logo ramène au tableau de bord.'],
        [18.2, 19.4, 'Au quotidien', 'Les quatre tâches fréquentes, toujours à portée de main.'],
        [18.2, 38.4, 'Carte à partager', 'La fabrique d’images pour les réseaux sociaux.'],
        [18.2, 55.5, 'Cinq rubriques', 'Elles se déplient ; la rubrique de la page en cours s’ouvre seule.'],
        [18.2, 90.3, 'Voir le site / Se déconnecter', 'Vérifier le résultat ou quitter en sécurité.'],
        [86.3, 6.4, 'Français / English', 'L’administration se lit dans les deux langues.'],
        [43.8, 40, 'Actions rapides', 'Un bouton mène directement aux gestes du jour.'],
        [31, 51.8, 'À traiter', 'Commandes, messages, brouillons et ruptures, en un coup d’œil.'],
        [33.5, 73, 'Raccourcis', 'Photos, prix, textes, annonce, actualité.'],
        [45.5, 93.3, 'Conseil du mois', 'Une idée de saison pour faire vivre le site.']
      ]
    },
    {
      label: 'Une page de gestion', img: 'miels', spots: [
        [55.6, 6.6, 'Fil d’Ariane', 'On sait toujours où l’on est et comment revenir.'],
        [54.8, 17.3, 'Titre et mode d’emploi', 'Une phrase simple explique quoi faire.'],
        [39.8, 30.2, 'Bouton principal', 'Ajouter un produit : il est créé masqué, sans risque.'],
        [45.4, 41, 'Onglets', 'Mes produits d’un côté, les gammes de l’autre.'],
        [58, 66, 'Saisie directe', 'Prix et stock se modifient dans la liste.'],
        [25.9, 75.7, 'Modifier la fiche', 'La page complète du produit.'],
        [72.5, 96.2, 'Enregistrer, toujours visible', 'La barre reste en bas de l’écran pendant le défilement.'],
        [18.2, 57.7, 'Sous-menu ouvert', 'La page active est surlignée en miel.']
      ]
    },
    {
      label: 'Une fenêtre d’édition', img: 'photos-popup', spots: [
        [9, 12.7, 'Légende', 'Le texte visible sous la photo.'],
        [21.5, 22, 'Description pour les malvoyants', 'L’accessibilité, rappelée à chaque photo.'],
        [6.5, 31.4, 'État', 'Brouillon, publiée ou masquée.'],
        [56, 40.7, 'Thème et saison', 'Pour classer la galerie.'],
        [32.5, 50, 'Carrousel', 'Afficher la photo sur l’accueil.'],
        [22, 55.7, 'Version anglaise', 'Repliée : elle ne gêne pas la saisie.'],
        [17.8, 61.7, 'Télécharger / Supprimer', 'Les actions sensibles, à part.'],
        [81.6, 69.6, 'Fermer / Enregistrer', 'Toujours au même endroit.'],
        [93.8, 6.3, 'Croix de fermeture', 'Ou la touche Échap.']
      ]
    }
  ];
})();
