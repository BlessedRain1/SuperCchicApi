using Microsoft.EntityFrameworkCore;
using OtpNet;
using SuperCChic_Shared;
using SuperCchic_Server.Data;

namespace SuperCchic_Server.Services;

// Service d'authentification : vérifie les mots de passe BCrypt et les codes TOTP
public class AuthService : IAuthService
{
    private readonly SuperCchicDbContext _db;

    public AuthService(SuperCchicDbContext db)
    {
        _db = db;
    }

    public async Task<LoginResult> LoginAsync(string codeEmploye, string motDePasse, CancellationToken cancellationToken = default)
    {
        var result = new LoginResult { Success = false, Requires2FA = false };
        var user = await _db.Utilisateurs
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.CodeEmploye == codeEmploye, cancellationToken);

        if (user == null)
            return result;

        if (!user.EstActif)
            return result;

        if (!BCrypt.Net.BCrypt.Verify(motDePasse, user.MotDePasseHache))
            return result;

        result.Success = true;
        result.Requires2FA = user.Utilise2FA;
        result.User = new UtilisateurInfo(user.Id, user.NomComplet, user.CodeEmploye, user.Role, user.Utilise2FA);
        return result;
    }

    public string HashPassword(string plainPassword)
    {
        return BCrypt.Net.BCrypt.HashPassword(plainPassword);
    }

    public async Task<bool> VerifyTotpAsync(string codeEmploye, string code, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(codeEmploye) || string.IsNullOrWhiteSpace(code))
            return false;

        var user = await _db.Utilisateurs
            .FirstOrDefaultAsync(u => u.CodeEmploye == codeEmploye, cancellationToken);
        if (user == null || !user.EstActif || !user.Utilise2FA || string.IsNullOrWhiteSpace(user.SecretTOTP))
            return false;

        var secretBytes = Base32Encoding.ToBytes(user.SecretTOTP);
        var totp = new Totp(secretBytes);
        var isValid = totp.VerifyTotp(code.Trim(), out _, new VerificationWindow(previous: 1, future: 1));
        return isValid;
    }

    public async Task<string?> Activate2FAAsync(string codeEmploye, string motDePasse, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(codeEmploye) || string.IsNullOrWhiteSpace(motDePasse))
            return null;

        var user = await _db.Utilisateurs
            .FirstOrDefaultAsync(u => u.CodeEmploye == codeEmploye, cancellationToken);
        if (user == null || !user.EstActif)
            return null;

        if (!BCrypt.Net.BCrypt.Verify(motDePasse, user.MotDePasseHache))
            return null;

        var secretBytes = KeyGeneration.GenerateRandomKey(20);
        var secretBase32 = Base32Encoding.ToString(secretBytes);
        user.SecretTOTP = secretBase32;
        user.Utilise2FA = false;
        await _db.SaveChangesAsync(cancellationToken);
        return secretBase32;
    }

    public async Task<bool> Confirm2FAAsync(string codeEmploye, string codeTotp, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(codeEmploye) || string.IsNullOrWhiteSpace(codeTotp))
            return false;

        var user = await _db.Utilisateurs
            .FirstOrDefaultAsync(u => u.CodeEmploye == codeEmploye, cancellationToken);
        if (user == null || !user.EstActif || string.IsNullOrWhiteSpace(user.SecretTOTP))
            return false;

        var secretBytes = Base32Encoding.ToBytes(user.SecretTOTP);
        var totp = new Totp(secretBytes);
        var isValid = totp.VerifyTotp(codeTotp.Trim(), out _, new VerificationWindow(previous: 1, future: 1));
        if (!isValid)
            return false;

        user.Utilise2FA = true;
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
