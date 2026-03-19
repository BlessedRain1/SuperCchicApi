using System.Text.Json.Serialization;

namespace SuperCchic_Server.Data;

/// <summary>
/// Structure du fichier seeddata.json pour remplir la BDD.
/// </summary>
public class SeedDataFile
{
    [JsonPropertyName("utilisateurs")]
    public List<SeedUtilisateur> Utilisateurs { get; set; } = new();

    [JsonPropertyName("configurationMagasin")]
    public List<SeedConfigurationMagasin> ConfigurationMagasin { get; set; } = new();

    [JsonPropertyName("produitsUnitaires")]
    public List<SeedProduitUnitaire> ProduitsUnitaires { get; set; } = new();

    [JsonPropertyName("produitsVrac")]
    public List<SeedProduitVrac> ProduitsVrac { get; set; } = new();

    [JsonPropertyName("membres")]
    public List<SeedMembre> Membres { get; set; } = new();
}

public class SeedUtilisateur
{
    [JsonPropertyName("nomComplet")]
    public string NomComplet { get; set; } = string.Empty;

    [JsonPropertyName("codeEmploye")]
    public string CodeEmploye { get; set; } = string.Empty;

    [JsonPropertyName("motDePasse")]
    public string MotDePasse { get; set; } = string.Empty;

    [JsonPropertyName("role")]
    public string Role { get; set; } = "Caissier";
}

public class SeedConfigurationMagasin
{
    [JsonPropertyName("tauxTPS")]
    public decimal TauxTPS { get; set; }

    [JsonPropertyName("tauxTVQ")]
    public decimal TauxTVQ { get; set; }

    [JsonPropertyName("nomMagasin")]
    public string NomMagasin { get; set; } = string.Empty;

    [JsonPropertyName("adresseMagasin")]
    public string? AdresseMagasin { get; set; }

    [JsonPropertyName("cheminSauvegardePDF")]
    public string? CheminSauvegardePDF { get; set; }
}

public class SeedProduitUnitaire
{
    [JsonPropertyName("nom")]
    public string Nom { get; set; } = string.Empty;

    [JsonPropertyName("departement")]
    public string Departement { get; set; } = string.Empty;

    [JsonPropertyName("estTaxable")]
    public bool EstTaxable { get; set; }

    [JsonPropertyName("quantiteEnStock")]
    public int QuantiteEnStock { get; set; }

    [JsonPropertyName("categorie")]
    public string? Categorie { get; set; }

    [JsonPropertyName("codeUpc")]
    public string CodeUpc { get; set; } = string.Empty;

    [JsonPropertyName("prixUnitaire")]
    public decimal PrixUnitaire { get; set; }
}

public class SeedProduitVrac
{
    [JsonPropertyName("nom")]
    public string Nom { get; set; } = string.Empty;

    [JsonPropertyName("departement")]
    public string Departement { get; set; } = string.Empty;

    [JsonPropertyName("estTaxable")]
    public bool EstTaxable { get; set; }

    [JsonPropertyName("quantiteEnStock")]
    public int QuantiteEnStock { get; set; }

    [JsonPropertyName("categorie")]
    public string? Categorie { get; set; }

    [JsonPropertyName("prixAuKg")]
    public decimal PrixAuKg { get; set; }

    [JsonPropertyName("codePLU")]
    public int CodePLU { get; set; }
}

public class SeedMembre
{
    [JsonPropertyName("numeroMembre")]
    public string NumeroMembre { get; set; } = string.Empty;

    [JsonPropertyName("nomClient")]
    public string? NomClient { get; set; }
}
