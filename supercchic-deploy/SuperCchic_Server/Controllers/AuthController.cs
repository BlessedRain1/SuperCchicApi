using Microsoft.AspNetCore.Mvc;
using SuperCchic_Server.Services;

namespace SuperCchic_Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    // Connexion : vérifie le code employé + mot de passe, avec 2FA si activée
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request?.CodeEmploye) || string.IsNullOrWhiteSpace(request.MotDePasse))
            return Unauthorized(new { message = "Code employé et mot de passe sont obligatoires." });

        var result = await _authService.LoginAsync(request.CodeEmploye, request.MotDePasse, cancellationToken);
        if (!result.Success || result.User == null)
            return Unauthorized(new { message = "Code employé ou mot de passe incorrect." });

        // Si l'utilisateur n'a pas activé la 2FA, connexion directe
        if (!result.Requires2FA)
            return Ok(new LoginResponse(result.User));

        // 2FA requise : si aucun code fourni, on demande au client de saisir le code
        if (string.IsNullOrWhiteSpace(request.Code2FA))
            return Unauthorized(new { message = "2FA_REQUISE" });

        var totpOk = await _authService.VerifyTotpAsync(request.CodeEmploye, request.Code2FA, cancellationToken);
        if (!totpOk)
            return Unauthorized(new { message = "Code 2FA invalide." });

        return Ok(new LoginResponse(result.User));
    }

    // Génère et enregistre un secret TOTP pour l'activation de la 2FA
    [HttpPost("activate-2fa")]
    public async Task<IActionResult> Activate2FA([FromBody] Activate2FARequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request?.CodeEmploye) || string.IsNullOrWhiteSpace(request.MotDePasse))
            return Unauthorized(new { message = "Code employé et mot de passe sont obligatoires." });

        var secret = await _authService.Activate2FAAsync(request.CodeEmploye, request.MotDePasse, cancellationToken);
        if (string.IsNullOrWhiteSpace(secret))
            return Unauthorized(new { message = "Identifiants invalides." });

        return Ok(new Activate2FAResponse(secret));
    }

    // Confirme l'activation 2FA avec un premier code TOTP valide
    [HttpPost("confirm-2fa")]
    public async Task<IActionResult> Confirm2FA([FromBody] Confirm2FARequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request?.CodeEmploye) || string.IsNullOrWhiteSpace(request.Code2FA))
            return BadRequest(new { message = "Code employé et code 2FA sont obligatoires." });

        var ok = await _authService.Confirm2FAAsync(request.CodeEmploye, request.Code2FA, cancellationToken);
        if (!ok)
            return BadRequest(new { message = "Code 2FA invalide." });

        return Ok();
    }
}

public record LoginRequest(string CodeEmploye, string MotDePasse, string? Code2FA = null);
public record Activate2FARequest(string CodeEmploye, string MotDePasse);
public record Confirm2FARequest(string CodeEmploye, string Code2FA);
public record Activate2FAResponse(string SecretBase32);
public record LoginResponse(UtilisateurInfo User);
