using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperCChic_Shared;
using SuperCchic_Server.Data;

namespace SuperCchic_Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RapportsController : ControllerBase
{
    private readonly SuperCchicDbContext _db;

    public RapportsController(SuperCchicDbContext db)
    {
        _db = db;
    }

    // Liste les rapports enregistrés, du plus récent au plus ancien. Filtres optionnels par type et période.
    [HttpGet]
    public async Task<ActionResult<List<Rapport>>> GetAll(
        [FromQuery] string? typeRapport,
        [FromQuery] DateTime? debut,
        [FromQuery] DateTime? fin,
        CancellationToken cancellationToken)
    {
        IQueryable<Rapport> query = _db.Rapports.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(typeRapport))
            query = query.Where(r => r.TypeRapport == typeRapport.Trim());
        if (debut.HasValue)
            query = query.Where(r => r.DateGeneration >= debut.Value);
        if (fin.HasValue)
            query = query.Where(r => r.DateGeneration <= fin.Value.AddDays(1));

        var list = await query.OrderByDescending(r => r.DateGeneration).ToListAsync(cancellationToken);
        return Ok(list);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Rapport>> GetById(int id, CancellationToken cancellationToken)
    {
        var rapport = await _db.Rapports.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (rapport == null)
            return NotFound(new { message = $"Aucun rapport trouvé avec l'Id {id}." });
        return Ok(rapport);
    }

    // Enregistre un nouveau rapport après génération d'un PDF.
    [HttpPost]
    public async Task<ActionResult<Rapport>> Create([FromBody] Rapport rapport, CancellationToken cancellationToken)
    {
        if (rapport == null || string.IsNullOrWhiteSpace(rapport.TypeRapport))
            return BadRequest(new { message = "Le corps doit contenir un rapport avec TypeRapport." });

        rapport.Id = 0;
        rapport.DateGeneration = DateTime.UtcNow;

        _db.Rapports.Add(rapport);
        await _db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = rapport.Id }, rapport);
    }
}
