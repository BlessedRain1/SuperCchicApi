using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SuperCChic_Shared;

// Produit vendu à l'unité, identifié par code-barres UPC.
[JsonDerivedType(typeof(ProduitUnitaire), typeDiscriminator: "Unitaire")]
public class ProduitUnitaire : Produit
{
    [Required]
    [MaxLength(20)]
    public string CodeUpc { get; set; } = string.Empty;

    [Required]
    public decimal PrixUnitaire { get; set; }

    public override decimal CalculerPrixFinal(decimal quantiteOuPoids)
    {
        return PrixUnitaire * quantiteOuPoids;
    }
}
