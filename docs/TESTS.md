# Plan et résultats des tests

**Date** : 28 décembre 2026. **Résultat** : 85 vérifications réussies sur 85.

**Méthode** : un script envoie de vraies requêtes HTTP à l'application (formulaires, cookies, jetons antiforgery), puis contrôle le résultat dans SQL Server. Les tests utilisent une base séparée, créée par les migrations. L'interface a ensuite été contrôlée dans un navigateur, en 1366 px et en 375 px de large.

## Scénarios du cahier des charges

| ID | Scénario | Résultat obtenu | État |
|---|---|---|---|
| T-01 | Inscription avec un e-mail déjà utilisé | Refus : « Un compte utilise déjà cette adresse e-mail. » (majuscules ignorées) | Réussi |
| T-02 | Identifiants invalides | Même message que l'e-mail existe ou non | Réussi |
| T-03 | Page Admin ouverte par un client | Erreur 403, en lecture comme en modification | Réussi |
| T-04 | Ajout d'un produit disponible au panier | Produit présent avec la bonne quantité | Réussi |
| T-05 | Quantité supérieure au stock | Refus à l'ajout et à la modification | Réussi |
| T-06 | Confirmation d'une commande valide | Commande, lignes, paiement et stock enregistrés | Réussi |
| T-07 | Historique client | Commande d'un autre client introuvable (404) | Réussi |
| T-08 | Changement de statut par un administrateur | Statut enregistré et historisé | Réussi |
| T-09 | Produit avec données invalides | Refus avec messages, rien en base | Réussi |
| T-10 | Annulation d'une commande | Stock restitué une seule fois, paiement annulé | Réussi |

## Vérifications complémentaires

| Domaine | Points vérifiés |
|---|---|
| Comptes | Mot de passe haché, mot de passe faible refusé, verrouillage après 5 échecs, compte désactivé refusé, changement de mot de passe |
| Sécurité | Jeton antiforgery obligatoire, redirection externe bloquée, texte malveillant encodé, faux fichier PNG refusé, adresse d'un autre client refusée |
| Formulaires | Messages en français affichés dans le navigateur sans envoi (inscription et produit), prix décimal accepté |
| Accès | Un visiteur est renvoyé vers la connexion pour le profil et le mot de passe |
| Assistant sans clé | Avis affiché, champ désactivé, erreur 503, rien enregistré |
| Assistant avec clé | **Testé avec un faux serveur local, pas avec le vrai Azure OpenAI** : catalogue transmis, prix issus de la base, produit inconnu ignoré, historique, pannes, limite de 10 questions par minute, conversation d'un autre client refusée |
| Rôles | Le gestionnaire accède seulement aux produits, au stock et aux commandes ; un administrateur ne peut pas désactiver son propre compte |
| Catalogue | Recherche, filtres, prix décimaux, tri, pagination, page inexistante |
| Totaux | 3 × 169,00 DH = 507,00 DH, remise de 10 % = 50,70 DH, livraison 59,00 DH, total 515,30 DH |
| Promotions | Code expiré refusé, pourcentage supérieur à 100 refusé |
| Paiement simulé | Refus puis acceptation, remboursement après annulation, confirmation impossible avant paiement |
| Concurrence | 4 clients pour 1 exemplaire : une seule commande. Trois envois simultanés du même panier : une seule commande |
| Administration | CRUD des produits, catégories, marques, fournisseurs et promotions, doublons refusés, éléments utilisés non supprimables |
| Stock | Pour chaque produit : stock = entrées - sorties |
