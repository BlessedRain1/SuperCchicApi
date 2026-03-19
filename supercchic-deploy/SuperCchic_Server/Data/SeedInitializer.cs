using Microsoft.EntityFrameworkCore;
using SuperCChic_Shared;
using SuperCchic_Server.Services;

namespace SuperCchic_Server.Data;

public static class SeedInitializer
{
    public static async Task SeedSiVideAsync(SuperCchicDbContext db, IAuthService authService, string contentRootPath)
    {
        var seedPath = Path.Combine(contentRootPath, "Data", "seeddata.json");

        var bddVide = !await db.Utilisateurs.AnyAsync();
        if (bddVide)
        {
            if (File.Exists(seedPath))
                await ChargerDepuisFichierAsync(db, authService, seedPath);
            else
                await CreerAdminEtConfigParDefautAsync(db, authService);
        }

        if (!await db.Membres.AnyAsync() && File.Exists(seedPath))
        {
            var json = await File.ReadAllTextAsync(seedPath);
            var seed = System.Text.Json.JsonSerializer.Deserialize<SeedDataFile>(json);
            if (seed?.Membres?.Count > 0)
            {
                foreach (var m in seed.Membres)
                    db.Membres.Add(new Membre { NumeroMembre = m.NumeroMembre, NomClient = m.NomClient, SoldePoints = 0 });
                await db.SaveChangesAsync();
            }
        }
    }

    private static async Task ChargerDepuisFichierAsync(SuperCchicDbContext db, IAuthService authService, string seedPath)
    {
        var json = await File.ReadAllTextAsync(seedPath);
        var seed = System.Text.Json.JsonSerializer.Deserialize<SeedDataFile>(json);
        if (seed == null) return;

        AjouterConfigurationMagasin(db, seed);
        AjouterUtilisateurs(db, authService, seed);
        AjouterProduitsUnitaires(db, seed);
        AjouterProduitsVrac(db, seed);
        await db.SaveChangesAsync();
    }

    private static void AjouterConfigurationMagasin(SuperCchicDbContext db, SeedDataFile seed)
    {
        foreach (var c in seed.ConfigurationMagasin)
        {
            db.ConfigurationMagasin.Add(new ConfigurationMagasin
            {
                TauxTPS = c.TauxTPS,
                TauxTVQ = c.TauxTVQ,
                NomMagasin = c.NomMagasin,
                AdresseMagasin = c.AdresseMagasin,
                CheminSauvegardePDF = c.CheminSauvegardePDF
            });
        }
    }

    private static void AjouterUtilisateurs(SuperCchicDbContext db, IAuthService authService, SeedDataFile seed)
    {
        foreach (var u in seed.Utilisateurs)
        {
            var role = ConvertirRole(u.Role);
            db.Utilisateurs.Add(new Utilisateur
            {
                NomComplet = u.NomComplet,
                CodeEmploye = u.CodeEmploye,
                MotDePasseHache = authService.HashPassword(u.MotDePasse),
                Role = role
            });
        }
    }

    private static RoleUtilisateur ConvertirRole(string roleJson)
    {
        if (string.Equals(roleJson, "Admin", StringComparison.OrdinalIgnoreCase))
            return RoleUtilisateur.Admin;
        if (string.Equals(roleJson, "Gerant", StringComparison.OrdinalIgnoreCase))
            return RoleUtilisateur.Gerant;
        return RoleUtilisateur.Caissier;
    }

    private static void AjouterProduitsUnitaires(SuperCchicDbContext db, SeedDataFile seed)
    {
        foreach (var p in seed.ProduitsUnitaires)
        {
            db.ProduitsUnitaires.Add(new ProduitUnitaire
            {
                Nom = p.Nom,
                Departement = p.Departement,
                EstTaxable = p.EstTaxable,
                QuantiteEnStock = p.QuantiteEnStock,
                Categorie = p.Categorie,
                ImageChemin = null,
                CodeUpc = p.CodeUpc,
                PrixUnitaire = p.PrixUnitaire
            });
        }
    }

    private static void AjouterProduitsVrac(SuperCchicDbContext db, SeedDataFile seed)
    {
        foreach (var p in seed.ProduitsVrac)
        {
            db.ProduitsVrac.Add(new ProduitVrac
            {
                Nom = p.Nom,
                Departement = p.Departement,
                EstTaxable = p.EstTaxable,
                QuantiteEnStock = p.QuantiteEnStock,
                Categorie = p.Categorie,
                ImageChemin = null,
                PrixAuKg = p.PrixAuKg,
                CodePLU = p.CodePLU
            });
        }
    }

    private static async Task CreerAdminEtConfigParDefautAsync(SuperCchicDbContext db, IAuthService authService)
    {
        if (!await db.Utilisateurs.AnyAsync())
        {
            db.Utilisateurs.Add(new Utilisateur
            {
                NomComplet = "Administrateur",
                CodeEmploye = "admin",
                MotDePasseHache = authService.HashPassword("Admin123!"),
                Role = RoleUtilisateur.Admin
            });
            await db.SaveChangesAsync();
        }
        if (!await db.ConfigurationMagasin.AnyAsync())
        {
            db.ConfigurationMagasin.Add(new ConfigurationMagasin
            {
                TauxTPS = 0.05m,
                TauxTVQ = 0.09975m,
                NomMagasin = "SuperCchic",
                AdresseMagasin = null,
                CheminSauvegardePDF = null
            });
            await db.SaveChangesAsync();
        }
    }
}
