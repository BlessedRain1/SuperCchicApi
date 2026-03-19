using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SuperCChic_Shared;

public class Transaction
{
    [Key]
    public int Id { get; set; }

    [Required]
    public DateTime DateCreation { get; set; }

    [Required]
    public decimal SousTotal { get; set; }

    [Required]
    public decimal Tps { get; set; }

    [Required]
    public decimal Tvq { get; set; }

    [Required]
    public decimal TotalFinal { get; set; }

    [Required]
    [MaxLength(50)]
    public string CodeCaissier { get; set; } = string.Empty;

    [Required]
    public EtatTransaction Etat { get; set; }

    [Required]
    public ModePaiement Paiement { get; set; }

    public int? MembreId { get; set; }

    [InverseProperty(nameof(LigneTransaction.Transaction))]
    public List<LigneTransaction> Lignes { get; set; } = new();
}
