using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace SuperCChic_Shared;

// Produit vendu au poids, identifié par code PLU.
[JsonDerivedType(typeof(ProduitVrac), typeDiscriminator: "Vrac")]
public class ProduitVrac : Produit
{
    [Required]
    public decimal PrixAuKg { get; set; }

    [Required]
    public int CodePLU { get; set; }

    public override decimal CalculerPrixFinal(decimal quantiteOuPoids)
    {
        return PrixAuKg * quantiteOuPoids;
    }
}
