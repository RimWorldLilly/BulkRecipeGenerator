# Bulk Recipe Generator (Lilly Edition)

Ce mod pour RimWorld 1.7 génère au démarrage des variantes de recettes en grande quantité, qui peuvent aussi être actualisées en cours de partie avec le bouton **Actualiser les recettes maintenant** des options du mod. Les quantités d'ingrédients, les quantités produites et le travail requis sont multipliés par le facteur choisi. Les paramètres sont organisés en **préréglages** indépendants.

## Fonctionnalités

- Créer plusieurs préréglages, les renommer, les activer, les réordonner, les dupliquer et les supprimer.
- Définir une liste de multiplicateurs par préréglage et choisir ceux qui seront générés. Les facteurs sont des entiers de 2 à 1 000 000.
- Sélectionner séparément les ateliers et les recettes pour chaque préréglage, ou appliquer le préréglage à tous les ateliers.
- Parcourir les ateliers et recettes par mod source.
- Le sélecteur de recettes affiche les catégories des produits sous forme d'arborescence repliable, comme le filtre de catégories du jeu. Les sous-catégories peuvent être développées ou repliées ; sélectionner une catégorie parente inclut toujours les recettes de tous ses descendants. Les recettes sans catégorie restent affichées séparément.
- Rechercher, filtrer selon l'état de sélection et sélectionner ou effacer les groupes visibles.
- Fusionner les ateliers cibles lorsque plusieurs préréglages demandent le même facteur pour une recette, sans créer de Def en double.

## Règles des cibles

Le préréglage doit être activé et comporter au moins un multiplicateur activé.

La portée des recettes est définie explicitement pour chaque préréglage. Un nouveau préréglage utilise par défaut **les recettes sélectionnées uniquement** et ne génère rien tant qu'au moins une recette n'est pas choisie. Activez **Utiliser toutes les recettes compatibles** pour inclure toutes les recettes compatibles. Les anciens préréglages retrouvent leur portée précédente à partir de leur ancienne liste de recettes.

| Portée des recettes | Portée des ateliers | Cibles générées |
|---|---|---|
| Toutes les recettes compatibles | Tous les ateliers compatibles | Toutes les recettes compatibles sur les ateliers qui peuvent les utiliser |
| Recettes sélectionnées uniquement | Tous les ateliers compatibles | Les recettes choisies sur tous les ateliers compatibles |
| Toutes les recettes compatibles | Ateliers sélectionnés uniquement | Toutes les recettes compatibles disponibles sur les ateliers choisis |
| Recettes sélectionnées uniquement | Ateliers sélectionnés uniquement | Intersection des recettes choisies et des ateliers capables de les utiliser |
| Recettes sélectionnées, aucune choisie | Toute portée d'atelier | Aucune variante générée |
| Ateliers sélectionnés, aucun choisi | Toute portée de recette | Aucune variante générée |

Lorsque les deux types de cible sont définis, ils sont combinés avec une logique ET. Une recette et un atelier choisis doivent correspondre à une combinaison réellement utilisable. L'option **Tous les ateliers** ignore la sélection individuelle des ateliers.

Si plusieurs préréglages demandent le même facteur pour la même recette source, un seul Def est créé et la liste des ateliers applicables est fusionnée.

## Utilisation

1. Activez Harmony et Bulk Recipe Generator.
2. Ouvrez les options du mod et modifiez le préréglage par défaut ou créez-en un.
3. Cochez les multiplicateurs à générer. Ajoutez au besoin un entier compris entre 2 et 1 000 000.
4. Utilisez **Choisir les ateliers** et **Choisir les recettes**. La recherche, le filtre par mod, l'arborescence repliable des catégories et le filtre d'état de sélection peuvent être combinés. Utilisez le contrôle +/- à côté d'une catégorie pour afficher ou masquer ses sous-catégories.
5. Après avoir modifié les paramètres, cliquez sur **Actualiser les recettes maintenant** dans les options globales. Un redémarrage applique également les paramètres.
6. Utilisez les variantes dans la liste des ordres de fabrication. Lorsque le menu contextuel est activé, faites un clic droit sur la recette d'origine pour afficher ses variantes.

Les Def de recettes sont créés au démarrage. Si les multiplicateurs, les cibles ou la limite de travail changent pendant une partie, cliquez sur **Actualiser les recettes maintenant** dans les options du mod pour recréer les Def et invalider le cache des recettes de tous les ateliers. Les ordres existants ne sont ni supprimés ni modifiés. Supprimez d'abord ceux qui utilisent des variantes désactivées.

## Options globales

- **Actualiser les recettes maintenant** : recrée les Def générés selon les préréglages actuels et actualise le cache des ateliers sans redémarrage.
- **Copier les paramètres des ordres d'origine** : lors de l'actualisation, chaque ordre de production existant sur un atelier des colons d'une carte chargée est copié vers chaque variante disponible sur cet atelier. Le mode de répétition, les quantités, les filtres d'ingrédients, les restrictions de travailleur, les plages de qualité et de durabilité ainsi que les paramètres de stockage sont conservés. Les ordres déjà créés ou modifiés ne sont pas remplacés. Désactivé par défaut.
- **Journalisation détaillée** : affiche des messages de diagnostic supplémentaires.
- **Menu contextuel** : affiche les variantes dans le menu contextuel de la recette d'origine. Sinon, elles apparaissent directement dans la liste de l'atelier.
- **Recettes pour objets de qualité** : autorise les recettes dont les produits possèdent un composant de qualité.
- **Même qualité pour tous les objets** : applique la même qualité à tous les objets produits.
- **Limite de travail maximale** : ignore une variante si le travail de la recette ou le travail multiplié dépasse la limite.
- **Supprimer les ordres utilisant des recettes générées** : supprime les ordres correspondants des ateliers des colons sur les cartes actuellement chargées. Vérifiez le nombre avant l'opération.

## Migration et sauvegardes

Lors de la première mise à jour, les anciennes listes globales de multiplicateurs et de multiplicateurs activés sont transférées vers un préréglage par défaut ciblant tous les ateliers. Les ordres utilisant des recettes générées peuvent rester dans la sauvegarde ; supprimez-les avant de désinstaller le mod. L'outil de suppression ne recherche que les ateliers des colons sur les cartes chargées.

## Compatibilité et licence

- Version prise en charge : RimWorld 1.7
- Dépendance requise : Harmony
- Package ID : **lilly.bulkrecipegenerator**
- La découverte utilise les Def chargés. La compatibilité avec toutes les combinaisons de mods et tous les systèmes de fabrication personnalisés n'est pas garantie.

Cette édition Lilly est un paquet indépendant basé sur le mod original de Lowlofir et la continuation de Mlie. Elle ne constitue pas la distribution Workshop d'origine et n'implique aucune approbation de leurs auteurs.

Projet original : https://ludeon.com/forums/index.php?topic=48838.0  
Code original : https://github.com/Lowlofir/BulkRecipeGenerator  
Continuation de Mlie : https://github.com/emipa606/BulkRecipeGenerator  
Workshop : https://steamcommunity.com/sharedfiles/filedetails/?id=2377889028  
Code Lilly Edition : https://github.com/RimWorldLilly/BulkRecipeGenerator

Licence MIT. Conservez les mentions de copyright et les conditions de [LICENSE.md](LICENSE.md) lors de la redistribution.
