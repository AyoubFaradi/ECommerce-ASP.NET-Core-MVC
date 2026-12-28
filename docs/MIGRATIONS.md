# Migrations Entity Framework Core

Une migration est une classe C# qui décrit un changement du schéma de la base. Les migrations sont dans `Cartly_MVC/Migrations`. SQL Server garde la liste de celles déjà appliquées dans la table `__EFMigrationsHistory`.

| Migration | Contenu |
|---|---|
| `InitialCreate` | Toutes les tables de la boutique, clés, index et contraintes |
| `AddChatTables` | Tables `ChatConversations` et `ChatMessages`, avec leur relation One-to-Many |

## Commandes

| Action | Console NuGet (Visual Studio) | Ligne de commande (racine du projet) |
|---|---|---|
| Créer ou mettre à jour la base | `Update-Database` | `dotnet ef database update --project Cartly_MVC` |
| Ajouter une migration | `Add-Migration NomDuChangement` | `dotnet ef migrations add NomDuChangement --project Cartly_MVC` |
| Retirer la dernière, si non appliquée | `Remove-Migration` | `dotnet ef migrations remove --project Cartly_MVC` |
| Générer un script SQL | `Script-Migration` | `dotnet ef migrations script --project Cartly_MVC -o script.sql` |

La première fois en ligne de commande, lancez `dotnet tool restore`.

## Modifier le modèle

1. Modifiez l'entité dans `Models` et, si besoin, `ApplicationDbContext`.
2. Ajoutez une migration avec un nom clair, par exemple `AddProductWeight`.
3. Relisez le fichier généré.
4. Mettez la base à jour.

## Exemple réel : créer une table et une relation

La migration `AddChatTables` a suivi ces étapes :

1. Créer les classes `ChatConversation` et `ChatMessage` dans `Models`.
2. Ajouter les deux `DbSet` dans `ApplicationDbContext`.
3. Décrire la relation dans `ConfigureChat` : `HasOne`, `WithMany`, `HasForeignKey`.
4. Lancer `Add-Migration AddChatTables`, relire le fichier, puis lancer `Update-Database`.

## S'entraîner : ajouter, modifier et supprimer une colonne

Travaillez sur une **copie**, avec une **autre base**. Le projet et `DB_Cartly` ne changent pas.

Depuis la racine du projet, créez la copie :

```powershell
Copy-Item . ..\Cartly_Entrainement -Recurse
```

Dans la copie, ouvrez `Cartly_MVC/appsettings.json` et remplacez `Database=DB_Cartly` par `Database=DB_Cartly_Entrainement`. **Ne sautez pas cette étape** : c'est elle qui protège la vraie base. Ouvrez ensuite la solution de la copie et compilez-la.

| Étape | Dans `Models/Product.cs` | Commandes | Code généré dans `Up` |
|---|---|---|---|
| Ajouter | Écrire `[MaxLength(30)]` puis `public string? Color { get; set; }` | `Add-Migration AddProductColor`, `Update-Database` | `AddColumn` |
| Modifier | Remplacer `30` par `60` | `Add-Migration ChangeProductColorLength`, `Update-Database` | `AlterColumn` |
| Supprimer | Effacer les deux lignes | `Add-Migration RemoveProductColor`, `Update-Database` | `DropColumn` |

Pour revenir en arrière d'une étape :

```powershell
Update-Database ChangeProductColorLength
```

La méthode `Down` recrée la colonne, mais **les valeurs supprimées sont perdues** : il faut donc une sauvegarde avant de supprimer une colonne. EF Core affiche d'ailleurs l'avertissement « may result in the loss of data ».

## Sauvegarder avant une mise à jour

Dans SSMS : clic droit sur `DB_Cartly`, **Tasks > Back Up**. Ou en SQL, dans un dossier existant :

```sql
BACKUP DATABASE DB_Cartly TO DISK = 'C:\Sauvegardes\DB_Cartly.bak';
```

## Repartir de zéro

Cette commande **supprime toutes les données** de la base :

```powershell
dotnet ef database drop --project Cartly_MVC
```

Au prochain lancement, l'application recrée la base et les données de démonstration.
