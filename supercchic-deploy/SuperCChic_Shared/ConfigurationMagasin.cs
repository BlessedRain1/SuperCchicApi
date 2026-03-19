using System.ComponentModel.DataAnnotations;

namespace SuperCChic_Shared;

// Configuration globale du magasin : taux de taxes, nom, adresse, chemin PDF.
public class ConfigurationMagasin
{
    [Key]
    public int Id { get; set; }

    [Required]
    public decimal TauxTPS { get; set; }

    [Required]
    public decimal TauxTVQ { get; set; }

    [Required]
    [MaxLength(200)]
    public string NomMagasin { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? AdresseMagasin { get; set; }

    // Chemin du dossier de sauvegarde des rapports PDF
    [MaxLength(500)]
    public string? CheminSauvegardePDF { get; set; }
}
