using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperCChic_Shared;
using SuperCchic_Server.Data;
using SuperCchic_Server.Services;

namespace SuperCchic_Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UtilisateursController : ControllerBase
{
    private readonly SuperCchicDbContext _db;
    private readonly IAuthService _authService;

    public UtilisateursController(SuperCchicDbContext db, IAuthService authService)
    {
        _db = db;
        _authService = authService;
    }

    // Retourne tous les utilisateurs sans exposer le mot de passe
    [HttpGet]
    public async Task<ActionResult<List<UtilisateurDto>>> GetAll(CancellationToken cancellationToken)
    {
        var list = await _db.Utilisateurs
            .AsNoTracking()
            .Select(u => new UtilisateurDto(u.Id, u.NomComplet, u.CodeEmploye, u.Role, u.EstActif, u.Utilise2FA))
            .ToListAsync(cancellationToken);
        return Ok(list);
    }

    // Retourne un utilisateur par son Id
    [HttpGet("{id:int}")]
    public async Task<ActionResult<UtilisateurDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var u = await _db.Utilisateurs
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new UtilisateurDto(x.Id, x.NomComplet, x.CodeEmploye, x.Role, x.EstActif, x.Utilise2FA))
            .FirstOrDefaultAsync(cancellationToken);
        if (u == null)
            return NotFound(new { message = "Aucun utilisateur trouvé avec l'Id spécifié." });
        return Ok(u);
    }

    // Crée un nouvel utilisateur, le mot de passe est haché avant d'être enregistré
    [HttpPost]
    public async Task<ActionResult<UtilisateurDto>> Create([FromBody] CreateUtilisateurRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.NomComplet) || string.IsNullOrWhiteSpace(request.CodeEmploye) || string.IsNullOrWhiteSpace(request.MotDePasse))
            return BadRequest(new { message = "NomComplet, CodeEmploye et MotDePasse sont obligatoires." });

        var exists = await _db.Utilisateurs.AnyAsync(x => x.CodeEmploye == request.CodeEmploye, cancellationToken);
        if (exists)
            return BadRequest(new { message = "Un utilisateur avec ce CodeEmploye existe déjà." });

        var user = new Utilisateur
        {
            NomComplet = request.NomComplet,
            CodeEmploye = request.CodeEmploye,
            MotDePasseHache = _authService.HashPassword(request.MotDePasse),
            Role = request.Role
        };
        _db.Utilisateurs.Add(user);
        await _db.SaveChangesAsync(cancellationToken);

        var dto = new UtilisateurDto(user.Id, user.NomComplet, user.CodeEmploye, user.Role, user.EstActif, user.Utilise2FA);
        return CreatedAtAction(nameof(GetById), new { id = user.Id }, dto);
    }

    // Met à jour un utilisateur (les champs null ou vides sont ignorés)
    [HttpPut("{id:int}")]
    public async Task<ActionResult<UtilisateurDto>> Update(int id, [FromBody] UpdateUtilisateurRequest request, CancellationToken cancellationToken)
    {
        var user = await _db.Utilisateurs.FindAsync(new object[] { id }, cancellationToken);
        if (user == null)
            return NotFound(new { message = "Aucun utilisateur trouvé avec l'Id spécifié." });

        if (!string.IsNullOrWhiteSpace(request.NomComplet))
            user.NomComplet = request.NomComplet;
        if (!string.IsNullOrWhiteSpace(request.CodeEmploye))
        {
            var exists = await _db.Utilisateurs.AnyAsync(x => x.CodeEmploye == request.CodeEmploye && x.Id != id, cancellationToken);
            if (exists)
                return BadRequest(new { message = "Un autre utilisateur utilise déjà ce CodeEmploye." });
            user.CodeEmploye = request.CodeEmploye;
        }
        if (request.Role.HasValue)
            user.Role = request.Role.Value;
        if (!string.IsNullOrWhiteSpace(request.MotDePasse))
            user.MotDePasseHache = _authService.HashPassword(request.MotDePasse);
        if (request.EstActif.HasValue)
            user.EstActif = request.EstActif.Value;

        await _db.SaveChangesAsync(cancellationToken);
        var dto = new UtilisateurDto(user.Id, user.NomComplet, user.CodeEmploye, user.Role, user.EstActif, user.Utilise2FA);
        return Ok(dto);
    }

    // Supprime un utilisateur
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var user = await _db.Utilisateurs.FindAsync(new object[] { id }, cancellationToken);
        if (user == null)
            return NotFound(new { message = "Aucun utilisateur trouvé avec l'Id spécifié." });
        _db.Utilisateurs.Remove(user);
        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

// DTO utilisateur (sans mot de passe)
public record UtilisateurDto(int Id, string NomComplet, string CodeEmploye, RoleUtilisateur Role, bool EstActif, bool Utilise2FA);

// Données pour créer un utilisateur (mot de passe en clair, haché côté API)
public record CreateUtilisateurRequest(string NomComplet, string CodeEmploye, string MotDePasse, RoleUtilisateur Role);

// Données pour mettre à jour un utilisateur (tous les champs sont optionnels)
public record UpdateUtilisateurRequest(string? NomComplet, string? CodeEmploye, string? MotDePasse, RoleUtilisateur? Role, bool? EstActif);
