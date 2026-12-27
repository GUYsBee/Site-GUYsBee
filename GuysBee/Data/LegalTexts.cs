namespace GuysBee.Data;

/// <summary>
/// Textes légaux proposés au départ. Ils restent modifiables dans l'admin (rubrique « Pages »)
/// et doivent être relus et complétés par l'apiculteur avant la mise en ligne.
/// </summary>
public static class LegalTexts
{
    public const string Cgv = """
        <p><strong>Projet à compléter et à faire valider avant la mise en ligne.</strong></p>
        <p>Version en vigueur au 27 décembre 2026.</p>

        <h2>1. Qui vend ?</h2>
        <p>GUY's Bee, apiculteur à 69690 Saint-Julien-sur-Bibost.<br />
        E-mail : <a href="mailto:contact@guysbee.com">contact@guysbee.com</a>, ou par le <a href="/Contact">formulaire de contact</a>.<br />
        Statut, adresse postale complète et numéro SIRET : à compléter.</p>

        <h2>2. À quoi s'appliquent ces conditions ?</h2>
        <p>Elles s'appliquent aux ventes et aux réservations faites sur ce site par des particuliers : miels et produits de la ruche, ateliers, visites, prestations et parrainages de ruche. Vous les acceptez en cochant la case prévue avant de confirmer votre commande. La version applicable est celle en ligne à cette date.</p>

        <h2>3. Nos produits</h2>
        <p>Les caractéristiques essentielles de chaque produit sont indiquées sur sa fiche. Le miel est un produit naturel : sa couleur, son goût et sa texture changent d'une récolte à l'autre, et il peut cristalliser. Ce n'est pas un défaut. Les photos sont présentées à titre indicatif.</p>
        <p>Les produits sont proposés dans la limite des stocks disponibles. Si un produit commandé n'est plus disponible, nous vous prévenons et vous remboursons.</p>
        <p>Le miel ne doit pas être donné aux enfants de moins de 12 mois. En cas d'allergie aux produits de la ruche (miel, pollen, propolis), demandez l'avis d'un professionnel de santé. Nos produits ne sont pas des médicaments.</p>

        <h2>4. Prix</h2>
        <p>Les prix sont indiqués en euros, toutes taxes comprises. Les frais de livraison sont ajoutés et affichés avant la confirmation de la commande. Le prix applicable est celui affiché au moment où vous commandez.</p>

        <h2>5. Commande</h2>
        <p>Vous composez votre panier, indiquez vos coordonnées et le mode de livraison, vérifiez le récapitulatif, corrigez-le si nécessaire, acceptez ces conditions puis confirmez la commande avec obligation de paiement. La vente est conclue après validation du paiement. Nous pouvons refuser une commande pour un motif légitime, par exemple un litige de paiement non réglé.</p>

        <h2>6. Paiement</h2>
        <p>Le paiement s'effectue en ligne, en une fois, via PayPal. Le paiement est traité par PayPal : GUY's Bee n'a pas accès à vos données bancaires.</p>

        <h2>7. Livraison et retrait</h2>
        <p>Selon les produits et les possibilités du moment, vous pouvez choisir :</p>
        <ul>
        <li>le retrait à Saint-Julien-sur-Bibost, sur rendez-vous ;</li>
        <li>l'envoi à domicile par Colissimo ;</li>
        <li>la livraison en point relais ;</li>
        <li>tout autre mode proposé au moment de la commande.</li>
        </ul>
        <p>Les zones desservies, les tarifs, le temps de préparation et les délais sont indiqués avant la confirmation. Sans date convenue, la livraison a lieu au plus tard 30 jours après la commande. En cas de retard, vous pouvez nous demander de livrer dans un nouveau délai raisonnable puis, si rien ne change, annuler la commande et être remboursé.</p>
        <p>Les risques vous sont transférés lorsque vous, ou la personne que vous désignez, prenez possession du colis. Si un colis arrive abîmé ou un pot cassé, écrivez-nous rapidement avec des photos : cela nous aide à régler la situation, sans rien retirer à vos droits.</p>

        <h2>8. Droit de rétractation (changer d'avis)</h2>
        <p>Vous disposez de 14 jours pour changer d'avis, sans avoir à vous justifier. Ce délai commence le lendemain de la réception du colis (du dernier colis en cas de livraison en plusieurs fois) ou, pour un service, le lendemain de la commande. S'il se termine un samedi, un dimanche ou un jour férié, il est prolongé jusqu'au premier jour ouvrable suivant.</p>
        <p>Il suffit de nous l'écrire clairement avant la fin du délai, par e-mail ou avec le formulaire ci-dessous. Vous avez ensuite 14 jours pour renvoyer les produits, complets et en bon état, à l'adresse de retour (à compléter). Les frais de retour sont à votre charge.</p>
        <p>Nous vous remboursons les produits et les frais de livraison standard au plus tard 14 jours après avoir été informés de votre décision, par le même moyen de paiement. Nous pouvons attendre d'avoir reçu les produits, ou la preuve de leur envoi.</p>
        <p>Le droit de rétractation ne s'applique pas :</p>
        <ul>
        <li>aux pots et produits descellés après la livraison, qui ne peuvent pas être repris pour des raisons d'hygiène ou de protection de la santé ;</li>
        <li>aux produits personnalisés à votre demande (par exemple, des petits pots pour un mariage ou un baptême) ;</li>
        <li>aux ateliers, visites et animations prévus à une date précise.</li>
        </ul>
        <h3>Formulaire de rétractation</h3>
        <blockquote>
        <p>À l'attention de GUY's Bee, 69690 Saint-Julien-sur-Bibost, contact@guysbee.com :</p>
        <p>Je vous notifie par la présente ma rétractation du contrat portant sur la vente du bien ou la prestation de service ci-dessous :<br />
        Commandé le / reçu le :<br />
        Numéro de commande :<br />
        Nom et adresse :<br />
        Date et signature (uniquement en cas d'envoi sur papier) :</p>
        </blockquote>

        <h2>9. Ateliers, visites et prestations</h2>
        <p>La date, le lieu, le tarif et le nombre de places sont indiqués avant la réservation, qui est confirmée après paiement. Si nous devons annuler (météo, état des colonies, sécurité, participants trop peu nombreux), nous vous proposons une autre date ou le remboursement intégral. Si vous ne pouvez pas venir, prévenez-nous au plus tôt : nous chercherons avec vous une solution.</p>
        <p>Une visite près des ruches comporte un risque de piqûre : signalez toute allergie avant de réserver et respectez les consignes données sur place. Les prestations sur devis suivent les conditions précisées dans le devis accepté.</p>

        <h2>10. Parrainage de ruche</h2>
        <p>Le contenu, la durée, le prix et les contreparties de chaque formule sont décrits avant la commande. Le parrainage ne vous rend pas propriétaire de la ruche ni des abeilles. L'apiculture dépend de la nature : les nouvelles et les récoltes suivent la saison. Si une contrepartie promise ne peut pas être fournie, nous vous proposons une solution équivalente ou un remboursement adapté.</p>

        <h2>11. Garanties légales</h2>
        <blockquote>
        <p><strong>Garantie légale de conformité</strong> (articles L217-3 et suivants du Code de la consommation) : vous disposez de 2 ans à compter de la délivrance pour signaler un produit non conforme. Pendant ce délai, un défaut apparu sur un produit neuf est présumé avoir existé à la livraison. Vous pouvez demander gratuitement la réparation ou le remplacement et, dans les cas prévus par la loi, une réduction du prix ou l'annulation de la vente avec remboursement.</p>
        <p><strong>Garantie des vices cachés</strong> (articles 1641 et suivants du Code civil) : vous disposez de 2 ans à compter de la découverte d'un défaut caché rendant le produit impropre à son usage. Vous pouvez choisir de rendre le produit contre remboursement ou de le garder avec une réduction du prix.</p>
        </blockquote>
        <p>Ces garanties ne prolongent pas la date de durabilité minimale d'un produit alimentaire, indiquée sur son emballage. Pour les mettre en œuvre, écrivez à <a href="mailto:contact@guysbee.com">contact@guysbee.com</a>.</p>

        <h2>12. Réclamation et médiation</h2>
        <p>Un souci ? Écrivez-nous d'abord, nous cherchons toujours une solution à l'amiable. Si votre réclamation écrite n'aboutit pas, vous pouvez saisir gratuitement, dans l'année qui la suit, le médiateur de la consommation : nom, adresse et site internet à compléter.</p>

        <h2>13. Responsabilité</h2>
        <p>Nous sommes responsables de la bonne exécution de votre commande. Nous ne le sommes pas lorsque le problème vient de vous, d'un tiers de façon imprévisible et insurmontable, ou d'un cas de force majeure. Cela ne limite pas les droits que la loi vous accorde.</p>

        <h2>14. Données personnelles</h2>
        <p>Les informations saisies servent à traiter votre commande, à la livrer et à respecter nos obligations. Le détail et vos droits sont expliqués dans la <a href="/p/confidentialite">politique de confidentialité</a>.</p>

        <h2>15. Textes et images</h2>
        <p>Les textes, photos, vidéos et logos de ce site ne peuvent pas être réutilisés sans notre accord écrit ou celui de leurs auteurs.</p>

        <h2>16. Droit applicable et litiges</h2>
        <p>Ces conditions sont soumises au droit français. À défaut d'accord amiable, le litige est porté devant le tribunal compétent selon les règles légales ; en tant que consommateur, vous pouvez notamment saisir celui du lieu où vous habitiez lors de la commande.</p>
        """;
}
