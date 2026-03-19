namespace SuperCChic_Shared;

// Méthodes d'extension pour les produits (promotion et prix effectif).
public static class ProduitExtensions
{
    // Retourne true si une promotion est active pour ce produit.
    public static bool PromotionActive(this Produit p)
    {
        if (!p.PrixPromotionnel.HasValue) return false;
        if (!p.DateFinPromo.HasValue) return true;
        return p.DateFinPromo.Value.Date >= DateTime.Today;
    }

    // Prix effectif : prix promo si active, sinon prix normal (unitaire ou au kg).
    public static decimal GetPrixEffectif(this Produit p)
    {
        if (p.PromotionActive() && p.PrixPromotionnel.HasValue)
            return p.PrixPromotionnel.Value;
        if (p is ProduitUnitaire u) return u.PrixUnitaire;
        if (p is ProduitVrac v) return v.PrixAuKg;
        return 0;
    }
}
