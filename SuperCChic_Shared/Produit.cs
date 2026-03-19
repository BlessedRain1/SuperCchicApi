using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SuperCChic_Shared;

// Classe de base pour tous les produits (unitaire et vrac).
// Le discriminateur TypeProduit permet la désérialisation polymorphique côté API.
[JsonPolymorphic(TypeDiscriminatorPropertyName = "typeProduit")]
[JsonDerivedType(typeof(ProduitUnitaire), typeDiscriminator: "Unitaire")]
[JsonDerivedType(typeof(ProduitVrac), typeDiscriminator: "Vrac")]
public abstract class Produit
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Nom { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Departement { get; set; } = string.Empty;

    // Si true, la TPS et TVQ s'appliquent sur ce produit
    public bool EstTaxable { get; set; }

    public int QuantiteEnStock { get; set; }

    // Produit restreint (alcool, tabac) : bloque la caisse libre-service
    public bool EstRestreint { get; set; }

    [MaxLength(100)]
    public string? Categorie { get; set; }

    [MaxLength(500)]
    public string? ImageChemin { get; set; }

    // Prix de vente réduit (optionnel, null = pas de promo)
    public decimal? PrixPromotionnel { get; set; }

    // Date de fin de la promo (null = permanente si PrixPromotionnel est défini)
    public DateTime? DateFinPromo { get; set; }

    // Seuil en dessous duquel une alerte de réapprovisionnement est envoyée
    public int SeuilAlerteStock { get; set; } = 10;

    // Calcule le prix total selon la quantité (unitaire) ou le poids en kg (vrac)
    public abstract decimal CalculerPrixFinal(decimal quantiteOuPoids);
}
