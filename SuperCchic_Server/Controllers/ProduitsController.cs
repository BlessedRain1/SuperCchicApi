using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperCChic_Shared;
using SuperCchic_Server.Data;

namespace SuperCchic_Server.Controllers;

public record UpdateStockRequest(int NouvelleQuantite);

[ApiController]
[Route("api/[controller]")]
public class ProduitsController : ControllerBase
{
    private readonly SuperCchicDbContext _db;

    public ProduitsController(SuperCchicDbContext db)
    {
        _db = db;
    }

    // Retourne tous les produits, avec filtres optionnels par nom et département
    [HttpGet]
    public async Task<ActionResult<List<Produit>>> GetAll([FromQuery] string? recherche, [FromQuery] string? departement, CancellationToken cancellationToken)
    {
        var query = _db.Produits.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(recherche))
            query = query.Where(p => p.Nom.Contains(recherche.Trim()));
        if (!string.IsNullOrWhiteSpace(departement))
            query = query.Where(p => p.Departement == departement.Trim());
        if (!string.IsNullOrWhiteSpace(recherche) || !string.IsNullOrWhiteSpace(departement))
            query = query.Take(50);
        var list = await query.ToListAsync(cancellationToken);
        return Ok(list);
    }

    // Retourne les produits dont le stock est en dessous du seuil d'alerte
    [HttpGet("alerte-stock")]
    public async Task<ActionResult<List<Produit>>> GetAlerteStock([FromQuery] int? seuil, CancellationToken cancellationToken)
    {
        var query = _db.Produits.AsNoTracking();
        if (seuil.HasValue)
            query = query.Where(p => p.QuantiteEnStock < seuil.Value);
        else
            query = query.Where(p => p.QuantiteEnStock < p.SeuilAlerteStock);
        var list = await query.ToListAsync(cancellationToken);
        return Ok(list);
    }

    // Recherche un produit par son code UPC (unitaire) ou PLU (vrac)
    [HttpGet("code/{code}")]
    public async Task<ActionResult<Produit>> GetByCode(string code, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code))
            return NotFound(new { message = "Code manquant." });

        var unitaire = await _db.ProduitsUnitaires
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.CodeUpc == code.Trim(), cancellationToken);
        if (unitaire != null)
            return Ok((Produit)unitaire);

        if (int.TryParse(code.Trim(), out var plu))
        {
            var vrac = await _db.ProduitsVrac
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.CodePLU == plu, cancellationToken);
            if (vrac != null)
                return Ok((Produit)vrac);
        }

        return NotFound(new { message = "Aucun produit trouvé pour ce code." });
    }

    // Retourne un produit par son Id
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Produit>> GetById(int id, CancellationToken cancellationToken)
    {
        var produit = await _db.Produits
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (produit == null)
            return NotFound(new { message = "Aucun produit trouvé avec l'Id spécifié." });
        return Ok(produit);
    }

    // Crée un nouveau produit (unitaire ou vrac)
    [HttpPost]
    public async Task<ActionResult<Produit>> Create([FromBody] Produit produit, CancellationToken cancellationToken)
    {
        if (produit == null)
            return BadRequest(new { message = "Le corps de la requête doit contenir un produit." });

        if (produit is ProduitUnitaire unitaire)
        {
            _db.ProduitsUnitaires.Add(unitaire);
            await _db.SaveChangesAsync(cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = unitaire.Id }, (Produit)unitaire);
        }

        if (produit is ProduitVrac vrac)
        {
            _db.ProduitsVrac.Add(vrac);
            await _db.SaveChangesAsync(cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = vrac.Id }, (Produit)vrac);
        }

        return BadRequest(new { message = "Le produit doit être de type ProduitUnitaire ou ProduitVrac." });
    }

    // Met à jour un produit existant
    [HttpPut("{id:int}")]
    public async Task<ActionResult<Produit>> Update(int id, [FromBody] Produit produit, CancellationToken cancellationToken)
    {
        if (produit == null || produit.Id != id)
            return BadRequest(new { message = "L'Id du produit dans le corps doit correspondre à l'Id dans l'URL." });

        if (produit is ProduitUnitaire unitaire)
        {
            var existing = await _db.ProduitsUnitaires.FindAsync(new object[] { id }, cancellationToken);
            if (existing == null)
                return NotFound(new { message = "Aucun produit unitaire trouvé avec l'Id spécifié." });
            existing.Nom = unitaire.Nom;
            existing.Departement = unitaire.Departement;
            existing.EstTaxable = unitaire.EstTaxable;
            existing.EstRestreint = unitaire.EstRestreint;
            existing.QuantiteEnStock = unitaire.QuantiteEnStock;
            existing.Categorie = unitaire.Categorie;
            existing.ImageChemin = unitaire.ImageChemin;
            existing.PrixPromotionnel = unitaire.PrixPromotionnel;
            existing.DateFinPromo = unitaire.DateFinPromo;
            existing.SeuilAlerteStock = unitaire.SeuilAlerteStock;
            existing.CodeUpc = unitaire.CodeUpc;
            existing.PrixUnitaire = unitaire.PrixUnitaire;
            await _db.SaveChangesAsync(cancellationToken);
            return Ok((Produit)existing);
        }

        if (produit is ProduitVrac vrac)
        {
            var existing = await _db.ProduitsVrac.FindAsync(new object[] { id }, cancellationToken);
            if (existing == null)
                return NotFound(new { message = "Aucun produit vrac trouvé avec l'Id spécifié." });
            existing.Nom = vrac.Nom;
            existing.Departement = vrac.Departement;
            existing.EstTaxable = vrac.EstTaxable;
            existing.EstRestreint = vrac.EstRestreint;
            existing.QuantiteEnStock = vrac.QuantiteEnStock;
            existing.Categorie = vrac.Categorie;
            existing.ImageChemin = vrac.ImageChemin;
            existing.PrixPromotionnel = vrac.PrixPromotionnel;
            existing.DateFinPromo = vrac.DateFinPromo;
            existing.PrixAuKg = vrac.PrixAuKg;
            existing.CodePLU = vrac.CodePLU;
            await _db.SaveChangesAsync(cancellationToken);
            return Ok((Produit)existing);
        }

        return BadRequest(new { message = "Le produit doit être de type ProduitUnitaire ou ProduitVrac." });
    }

    // Réapprovisionne le stock d'un produit
    [HttpPatch("{id:int}/stock")]
    public async Task<IActionResult> UpdateStock(int id, [FromBody] UpdateStockRequest request, CancellationToken cancellationToken)
    {
        var produit = await _db.Produits.FindAsync(new object[] { id }, cancellationToken);
        if (produit == null)
            return NotFound(new { message = $"Aucun produit trouvé avec l'Id {id}. Impossible de mettre à jour le stock." });
        produit.QuantiteEnStock = request.NouvelleQuantite;
        await _db.SaveChangesAsync(cancellationToken);
        return Ok(new { id = produit.Id, quantiteEnStock = produit.QuantiteEnStock });
    }

    // Supprime un produit
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var produit = await _db.Produits.FindAsync(new object[] { id }, cancellationToken);
        if (produit == null)
            return NotFound(new { message = "Aucun produit trouvé avec l'Id spécifié. Impossible de supprimer." });
        _db.Produits.Remove(produit);
        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
