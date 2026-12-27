# Migrations Entity Framework Core

Une migration est une classe C# qui décrit un changement du schéma de la base. Les migrations sont dans `ECommerce_MVC/Migrations`. SQL Server garde la liste de celles déjà appliquées dans la table `__EFMigrationsHistory`.

| Migration | Contenu |
|---|---|
| `InitialCreate` | Toutes les tables, clés, index et contraintes |

## Commandes

| Action | Console NuGet (Visual Studio) | Ligne de commande (racine du projet) |
|---|---|---|
| Créer ou mettre à jour la base | `Update-Database` | `dotnet ef database update --project ECommerce_MVC` |
| Ajouter une migration | `Add-Migration NomDuChangement` | `dotnet ef migrations add NomDuChangement --project ECommerce_MVC` |
| Retirer la dernière, si non appliquée | `Remove-Migration` | `dotnet ef migrations remove --project ECommerce_MVC` |
| Générer un script SQL | `Script-Migration` | `dotnet ef migrations script --project ECommerce_MVC -o script.sql` |

La première fois en ligne de commande, lancez `dotnet tool restore`.

## Modifier le modèle

1. Modifiez l'entité dans `Models` et, si besoin, `ApplicationDbContext`.
2. Ajoutez une migration avec un nom clair, par exemple `AddProductWeight`.
3. Relisez le fichier généré.
4. Mettez la base à jour.

## Sauvegarder avant une mise à jour

Dans SSMS : clic droit sur `DB_ECommerce`, **Tasks > Back Up**. Ou en SQL, dans un dossier existant :

```sql
BACKUP DATABASE DB_ECommerce TO DISK = 'C:\Sauvegardes\DB_ECommerce.bak';
```

## Repartir de zéro

Cette commande **supprime toutes les données** de la base :

```powershell
dotnet ef database drop --project ECommerce_MVC
```

Au prochain lancement, l'application recrée la base et les données de démonstration.
