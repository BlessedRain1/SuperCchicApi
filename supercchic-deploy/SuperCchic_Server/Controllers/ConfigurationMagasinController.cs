using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperCChic_Shared;
using SuperCchic_Server.Data;

namespace SuperCchic_Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ConfigurationMagasinController : ControllerBase
{
    private readonly SuperCchicDbContext _db;

    public ConfigurationMagasinController(SuperCchicDbContext db)
    {
        _db = db;
    }

    // Retourne la configuration du magasin (première entrée).
    [HttpGet]
    public async Task<ActionResult<ConfigurationMagasin>> Get(CancellationToken cancellationToken)
    {
        var config = await _db.ConfigurationMagasin.FirstOrDefaultAsync(cancellationToken);
        if (config == null)
            return NotFound(new { message = "Aucune configuration magasin en base de données." });
        return Ok(config);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ConfigurationMagasin>> GetById(int id, CancellationToken cancellationToken)
    {
        var config = await _db.ConfigurationMagasin
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (config == null)
            return NotFound(new { message = $"Aucune configuration trouvée avec l'Id {id}." });
        return Ok(config);
    }

    [HttpPost]
    public async Task<ActionResult<ConfigurationMagasin>> Create([FromBody] ConfigurationMagasin config, CancellationToken cancellationToken)
    {
        if (config == null)
            return BadRequest(new { message = "Corps de requête manquant." });
        config.Id = 0;
        _db.ConfigurationMagasin.Add(config);
        await _db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = config.Id }, config);
    }

    // Met à jour les paramètres du magasin (taux taxes, nom, adresse, chemin PDF).
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ConfigurationMagasin>> Update(int id, [FromBody] ConfigurationMagasin config, CancellationToken cancellationToken)
    {
        if (config == null || config.Id != id)
            return BadRequest(new { message = "Id incohérent." });

        var existing = await _db.ConfigurationMagasin.FindAsync(new object[] { id }, cancellationToken);
        if (existing == null)
            return NotFound(new { message = $"Aucune configuration trouvée avec l'Id {id}. Impossible de mettre à jour." });

        existing.TauxTPS = config.TauxTPS;
        existing.TauxTVQ = config.TauxTVQ;
        existing.NomMagasin = config.NomMagasin;
        existing.AdresseMagasin = config.AdresseMagasin;
        existing.CheminSauvegardePDF = config.CheminSauvegardePDF;

        await _db.SaveChangesAsync(cancellationToken);
        return Ok(existing);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var config = await _db.ConfigurationMagasin.FindAsync(new object[] { id }, cancellationToken);
        if (config == null)
            return NotFound(new { message = $"Aucune configuration trouvée avec l'Id {id}. Impossible de supprimer." });
        _db.ConfigurationMagasin.Remove(config);
        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
