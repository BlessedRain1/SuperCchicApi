using SuperCChic_Shared;

namespace SuperCchic_Server.Services;

// Interface du service d'authentification
public interface IAuthService
{
    // Vérifie le code employé et le mot de passe, retourne le résultat
    Task<LoginResult> LoginAsync(string codeEmploye, string motDePasse, CancellationToken cancellationToken = default);

    // Hache un mot de passe en clair pour le stocker en BDD
    string HashPassword(string plainPassword);

    // Vérifie un code TOTP à 6 chiffres (Google Authenticator ou autre)
    Task<bool> VerifyTotpAsync(string codeEmploye, string code, CancellationToken cancellationToken = default);

    // Génère un secret TOTP et le sauvegarde en BDD (étape 1 de l'activation 2FA)
    Task<string?> Activate2FAAsync(string codeEmploye, string motDePasse, CancellationToken cancellationToken = default);

    // Confirme l'activation 2FA avec un premier code valide (étape 2 de l'activation)
    Task<bool> Confirm2FAAsync(string codeEmploye, string codeTotp, CancellationToken cancellationToken = default);
}

// Résultat d'une tentative de connexion
public class LoginResult
{
    public bool Success { get; set; }
    public bool Requires2FA { get; set; }
    public UtilisateurInfo? User { get; set; }
}

// Infos utilisateur retournées après connexion (sans mot de passe)
public record UtilisateurInfo(int Id, string NomComplet, string CodeEmploye, RoleUtilisateur Role, bool Utilise2FA);
