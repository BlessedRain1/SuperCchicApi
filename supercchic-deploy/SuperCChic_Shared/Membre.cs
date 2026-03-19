using System.ComponentModel.DataAnnotations;

namespace SuperCChic_Shared;

// Membre du programme de fidélité (carte virtuelle). 1 $ dépensé = 1 point.
public class Membre
{
    [Key]
    public int Id { get; set; }

    // Numéro de carte membre (identifiant client pour la caisse)
    [Required]
    [MaxLength(50)]
    public string NumeroMembre { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? NomClient { get; set; }

    public int SoldePoints { get; set; }
}
