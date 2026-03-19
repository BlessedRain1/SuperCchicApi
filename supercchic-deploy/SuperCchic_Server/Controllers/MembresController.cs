using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperCChic_Shared;
using SuperCchic_Server.Data;

namespace SuperCchic_Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MembresController : ControllerBase
{
    private readonly SuperCchicDbContext _db;

    public MembresController(SuperCchicDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<Membre>>> GetAll(CancellationToken cancellationToken)
    {
        var list = await _db.Membres.AsNoTracking().ToListAsync(cancellationToken);
        return Ok(list);
    }

    // Récupère un membre par numéro de carte (pour la caisse)
    [HttpGet("numero/{numero}")]
    public async Task<ActionResult<Membre>> GetByNumero(string numero, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(numero))
            return NotFound(new { message = "Numéro membre manquant." });
        var membre = await _db.Membres
            .FirstOrDefaultAsync(m => m.NumeroMembre == numero.Trim(), cancellationToken);
        if (membre == null)
            return NotFound(new { message = "Aucun membre trouvé pour ce numéro." });
        return Ok(membre);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Membre>> GetById(int id, CancellationToken cancellationToken)
    {
        var membre = await _db.Membres.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (membre == null)
            return NotFound(new { message = $"Aucun membre trouvé avec l'Id {id}." });
        return Ok(membre);
    }

    [HttpPost]
    public async Task<ActionResult<Membre>> Create([FromBody] Membre membre, CancellationToken cancellationToken)
    {
        if (membre == null || string.IsNullOrWhiteSpace(membre.NumeroMembre))
            return BadRequest(new { message = "Numéro membre requis." });
        membre.Id = 0;
        membre.SoldePoints = 0;
        _db.Membres.Add(membre);
        await _db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = membre.Id }, membre);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<Membre>> Update(int id, [FromBody] Membre membre, CancellationToken cancellationToken)
    {
        if (membre == null || membre.Id != id)
            return BadRequest(new { message = "Id incohérent." });
        var existing = await _db.Membres.FindAsync(new object[] { id }, cancellationToken);
        if (existing == null)
            return NotFound(new { message = $"Aucun membre trouvé avec l'Id {id}. Impossible de mettre à jour." });
        existing.NumeroMembre = membre.NumeroMembre;
        existing.NomClient = membre.NomClient;
        existing.SoldePoints = membre.SoldePoints;
        await _db.SaveChangesAsync(cancellationToken);
        return Ok(existing);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var membre = await _db.Membres.FindAsync(new object[] { id }, cancellationToken);
        if (membre == null)
            return NotFound(new { message = $"Aucun membre trouvé avec l'Id {id}. Impossible de supprimer." });
        _db.Membres.Remove(membre);
        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
