using System.ComponentModel.DataAnnotations;

namespace SuperCChic_Shared;

public class Utilisateur
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string NomComplet { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string CodeEmploye { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string MotDePasseHache { get; set; } = string.Empty;

    [Required]
    public RoleUtilisateur Role { get; set; }

    public bool EstActif { get; set; } = true;

    public bool Utilise2FA { get; set; }

    [MaxLength(100)]
    public string? SecretTOTP { get; set; }
}
