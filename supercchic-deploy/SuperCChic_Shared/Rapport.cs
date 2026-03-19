using System.ComponentModel.DataAnnotations;

namespace SuperCChic_Shared;

// Log d'un rapport généré : période, résumé JSON et chemin du PDF.
public class Rapport
{
    [Key]
    public int Id { get; set; }

    // Type : "Periode", "Mensuel" ou "Cloture"
    [Required]
    [MaxLength(50)]
    public string TypeRapport { get; set; } = string.Empty;

    public DateTime DateGeneration { get; set; }

    public DateTime? PeriodeDebut { get; set; }
    public DateTime? PeriodeFin { get; set; }

    // Utilisé pour les rapports mensuels
    public int? Annee { get; set; }
    public int? Mois { get; set; }

    [MaxLength(200)]
    public string? NomMagasin { get; set; }

    // Résumé JSON (CA, nombre de transactions, panier moyen...)
    public string? ResumeJson { get; set; }

    [MaxLength(500)]
    public string? CheminPdf { get; set; }
}
