using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperCChic_Shared;
using SuperCchic_Server.Data;

namespace SuperCchic_Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TransactionsController : ControllerBase
{
    private readonly SuperCchicDbContext _db;

    public TransactionsController(SuperCchicDbContext db)
    {
        _db = db;
    }

    // Historique des transactions : filtre par dates et par membre optionnellement
    [HttpGet("history")]
    public async Task<ActionResult<List<TransactionAvecLignes>>> GetHistory(
        [FromQuery] DateTime? debut,
        [FromQuery] DateTime? fin,
        [FromQuery] int? membreId,
        [FromQuery] string? numeroMembre,
        CancellationToken cancellationToken)
    {
        var query = _db.Transactions
            .AsNoTracking()
            .Include(tr => tr.Lignes)
            .ThenInclude(l => l.Produit)
            .Where(tr => tr.Etat == EtatTransaction.Payee);

        if (membreId.HasValue)
            query = query.Where(tr => tr.MembreId == membreId.Value);
        else if (!string.IsNullOrWhiteSpace(numeroMembre))
        {
            var membre = await _db.Membres
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.NumeroMembre == numeroMembre.Trim(), cancellationToken);
            if (membre != null)
                query = query.Where(tr => tr.MembreId == membre.Id);
        }

        if (debut.HasValue)
            query = query.Where(tr => tr.DateCreation >= debut.Value);
        if (fin.HasValue)
            query = query.Where(tr => tr.DateCreation <= fin.Value.AddDays(1));

        var list = await query
            .OrderByDescending(tr => tr.DateCreation)
            .ToListAsync(cancellationToken);

        var result = list.Select(t => new TransactionAvecLignes(t)).ToList();
        return Ok(result);
    }

    // Retourne toutes les transactions
    [HttpGet]
    public async Task<ActionResult<List<Transaction>>> GetAll(CancellationToken cancellationToken)
    {
        var list = await _db.Transactions
            .AsNoTracking()
                        .ToListAsync(cancellationToken);
        return Ok(list);
    }

    // Récupère une transaction par Id avec ses lignes et les produits associés
    [HttpGet("{id:int}")]
    public async Task<ActionResult<TransactionAvecLignes>> GetById(int id, CancellationToken cancellationToken)
    {
        var t = await _db.Transactions
            .AsNoTracking()
            .Include(tr => tr.Lignes)
            .ThenInclude(l => l.Produit)
            .FirstOrDefaultAsync(tr => tr.Id == id, cancellationToken);
        if (t == null)
            return NotFound(new { message = "Aucune transaction trouvée avec l'Id spécifié." });
        return Ok(new TransactionAvecLignes(t));
    }

    // Crée une transaction, vérifie les stocks et décrémente après la vente
    [HttpPost]
    public async Task<ActionResult<Transaction>> Create([FromBody] Transaction transaction, CancellationToken cancellationToken)
    {
        if (transaction == null)
            return BadRequest(new { message = "Le corps de la requête doit contenir une transaction (avec ou sans lignes)." });

        var lignes = transaction.Lignes ?? new List<LigneTransaction>();

        await using var dbTransaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var erreurValidation = await ValiderStockLignesAsync(lignes, cancellationToken);
            if (erreurValidation != null)
            {
                await dbTransaction.RollbackAsync(cancellationToken);
                return erreurValidation;
            }

            PreparerTransactionPourInsert(transaction, lignes);
            _db.Transactions.Add(transaction);
            await _db.SaveChangesAsync(cancellationToken);

            await AppliquerFideliteMembreAsync(transaction, cancellationToken);
            await DecrementerStocksAsync(lignes, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
            await dbTransaction.CommitAsync(cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = transaction.Id }, transaction);
        }
        catch (Exception ex)
        {
            await dbTransaction.RollbackAsync(cancellationToken);
            return BadRequest(new { message = "Erreur lors de l'enregistrement de la transaction : " + ex.Message });
        }
    }

    // Vérifie que chaque produit a assez de stock avant de créer la transaction
    private async Task<ActionResult<Transaction>?> ValiderStockLignesAsync(List<LigneTransaction> lignes, CancellationToken cancellationToken)
    {
        foreach (var ligne in lignes)
        {
            var produit = await _db.Produits.FindAsync(new object[] { ligne.ProduitId }, cancellationToken);
            if (produit == null)
                return BadRequest(new { message = $"Produit Id {ligne.ProduitId} introuvable." });

            if (produit is ProduitUnitaire)
            {
                var qteRequise = (int)Math.Ceiling(ligne.Quantite);
                if (produit.QuantiteEnStock < qteRequise)
                    return BadRequest(new { message = $"Rupture de stock : {produit.Nom}. Stock disponible : {produit.QuantiteEnStock}, demandé : {qteRequise}." });
            }
            else if (produit is ProduitVrac && produit.QuantiteEnStock <= 0)
            {
                return BadRequest(new { message = $"Produit vrac indisponible : {produit.Nom}." });
            }
        }
        return null;
    }

    // Remet les Id à 0 pour laisser EF Core les générer
    private static void PreparerTransactionPourInsert(Transaction transaction, List<LigneTransaction> lignes)
    {
        transaction.Id = 0;
        transaction.Lignes = lignes;
        foreach (var ligne in transaction.Lignes)
        {
            ligne.Id = 0;
            ligne.TransactionId = 0;
            ligne.Transaction = null!;
            ligne.Produit = null!;
        }
    }

    // Ajoute des points de fidélité au membre si la transaction est associée à un compte
    private async Task AppliquerFideliteMembreAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        if (!transaction.MembreId.HasValue || transaction.Etat != EtatTransaction.Payee) return;
        var membre = await _db.Membres.FindAsync(new object[] { transaction.MembreId.Value }, cancellationToken);
        if (membre == null) return;
        membre.SoldePoints += (int)Math.Round(transaction.TotalFinal);
    }

    // Décrémente le stock des produits unitaires (le vrac n'a pas de stock à décrémenter)
    private async Task DecrementerStocksAsync(List<LigneTransaction> lignes, CancellationToken cancellationToken)
    {
        foreach (var ligne in lignes)
        {
            var produit = await _db.Produits.FindAsync(new object[] { ligne.ProduitId }, cancellationToken);
            if (produit is ProduitUnitaire unitaire)
            {
                var qteVendue = (int)Math.Ceiling(ligne.Quantite);
                unitaire.QuantiteEnStock -= qteVendue;
            }
        }
    }

    // Met à jour une transaction existante
    [HttpPut("{id:int}")]
    public async Task<ActionResult<Transaction>> Update(int id, [FromBody] Transaction transaction, CancellationToken cancellationToken)
    {
        if (transaction == null || transaction.Id != id)
            return BadRequest(new { message = "Le corps de la requête doit contenir une transaction dont l'Id correspond à l'Id dans l'URL." });

        var existing = await _db.Transactions
            .Include(tr => tr.Lignes)
            .FirstOrDefaultAsync(tr => tr.Id == id, cancellationToken);
        if (existing == null)
            return NotFound(new { message = "Aucune transaction trouvée avec l'Id spécifié. Impossible de mettre à jour." });

        existing.DateCreation = transaction.DateCreation;
        existing.SousTotal = transaction.SousTotal;
        existing.Tps = transaction.Tps;
        existing.Tvq = transaction.Tvq;
        existing.TotalFinal = transaction.TotalFinal;
        existing.CodeCaissier = transaction.CodeCaissier;
        existing.Etat = transaction.Etat;
        existing.Paiement = transaction.Paiement;

        if (transaction.Lignes != null && transaction.Lignes.Count > 0)
        {
            existing.Lignes.Clear();
            foreach (var l in transaction.Lignes)
            {
                existing.Lignes.Add(new LigneTransaction
                {
                    Quantite = l.Quantite,
                    PrixUnitaireApplique = l.PrixUnitaireApplique,
                    PrixUnitaireOriginal = l.PrixUnitaireOriginal,
                    SousTotalLigne = l.SousTotalLigne,
                    ProduitId = l.ProduitId,
                    TransactionId = id
                });
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Ok(existing);
    }

    // Supprime une transaction et ses lignes
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var t = await _db.Transactions.FindAsync(new object[] { id }, cancellationToken);
        if (t == null)
            return NotFound(new { message = "Aucune transaction trouvée avec l'Id spécifié. Impossible de supprimer." });
        _db.Transactions.Remove(t);
        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

// DTO utilisé pour retourner une transaction avec ses lignes sans références circulaires JSON
public class TransactionAvecLignes
{
    public int Id { get; set; }
    public DateTime DateCreation { get; set; }
    public decimal SousTotal { get; set; }
    public decimal Tps { get; set; }
    public decimal Tvq { get; set; }
    public decimal TotalFinal { get; set; }
    public string CodeCaissier { get; set; } = string.Empty;
    public EtatTransaction Etat { get; set; }
    public ModePaiement Paiement { get; set; }
    public List<LigneTransactionDto> Lignes { get; set; } = new List<LigneTransactionDto>();

    public TransactionAvecLignes(Transaction t)
    {
        Id = t.Id;
        DateCreation = t.DateCreation;
        SousTotal = t.SousTotal;
        Tps = t.Tps;
        Tvq = t.Tvq;
        TotalFinal = t.TotalFinal;
        CodeCaissier = t.CodeCaissier;
        Etat = t.Etat;
        Paiement = t.Paiement;
        if (t.Lignes != null)
        {
            foreach (var l in t.Lignes)
            {
                Lignes.Add(new LigneTransactionDto(l));
            }
        }
    }
}

// DTO pour une ligne de transaction
public class LigneTransactionDto
{
    public int Id { get; set; }
    public decimal Quantite { get; set; }
    public decimal PrixUnitaireApplique { get; set; }
    public decimal SousTotalLigne { get; set; }
    public int ProduitId { get; set; }

    [JsonIgnore]
    public Produit? Produit { get; set; }

    public LigneTransactionDto(LigneTransaction l)
    {
        Id = l.Id;
        Quantite = l.Quantite;
        PrixUnitaireApplique = l.PrixUnitaireApplique;
        SousTotalLigne = l.SousTotalLigne;
        ProduitId = l.ProduitId;
        Produit = l.Produit;
    }
}
