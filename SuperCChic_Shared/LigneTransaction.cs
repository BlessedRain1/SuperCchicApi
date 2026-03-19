using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace SuperCChic_Shared;

public class LigneTransaction : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    [Key]
    public int Id { get; set; }

    [Required]
    private decimal _quantite;
    public decimal Quantite
    {
        get => _quantite;
        set { _quantite = value; OnPropertyChanged(); }
    }

    [Required]
    public decimal PrixUnitaireApplique { get; set; }

    public decimal? PrixUnitaireOriginal { get; set; }

    [Required]
    private decimal _sousTotalLigne;
    public decimal SousTotalLigne
    {
        get => _sousTotalLigne;
        set { _sousTotalLigne = value; OnPropertyChanged(); }
    }

    [Required]
    [ForeignKey(nameof(Produit))]
    public int ProduitId { get; set; }

    public Produit? Produit { get; set; }

    [Required]
    [ForeignKey(nameof(Transaction))]
    public int TransactionId { get; set; }

    [JsonIgnore]
    public Transaction? Transaction { get; set; }
}
