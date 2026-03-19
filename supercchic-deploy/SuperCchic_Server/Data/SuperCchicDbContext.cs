using Microsoft.EntityFrameworkCore;
using SuperCChic_Shared;

namespace SuperCchic_Server.Data;

// TPH : ProduitUnitaire et ProduitVrac partagent la même table Produits avec un discriminateur
public class SuperCchicDbContext : DbContext
{
    public SuperCchicDbContext(DbContextOptions<SuperCchicDbContext> options)
        : base(options)
    {
    }

    public DbSet<Produit> Produits => Set<Produit>();
    public DbSet<ProduitUnitaire> ProduitsUnitaires => Set<ProduitUnitaire>();
    public DbSet<ProduitVrac> ProduitsVrac => Set<ProduitVrac>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<LigneTransaction> LigneTransactions => Set<LigneTransaction>();
    public DbSet<Utilisateur> Utilisateurs => Set<Utilisateur>();
    public DbSet<ConfigurationMagasin> ConfigurationMagasin => Set<ConfigurationMagasin>();
    public DbSet<Membre> Membres => Set<Membre>();
    public DbSet<Rapport> Rapports => Set<Rapport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // TPH : une seule table Produits avec discriminateur TypeProduit
        modelBuilder.Entity<Produit>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasDiscriminator<string>("TypeProduit")
                .HasValue<ProduitUnitaire>("Unitaire")
                .HasValue<ProduitVrac>("Vrac");
        });

        modelBuilder.Entity<ProduitUnitaire>(entity =>
        {
            entity.Property(e => e.CodeUpc).HasMaxLength(20);
            entity.Property(e => e.PrixUnitaire).HasPrecision(18, 2);
        });

        modelBuilder.Entity<ProduitVrac>(entity =>
        {
            entity.Property(e => e.PrixAuKg).HasPrecision(18, 2);
        });

        // Transaction <-> LigneTransaction (one-to-many)
        modelBuilder.Entity<LigneTransaction>(entity =>
        {
            entity.HasOne(l => l.Transaction)
                .WithMany(t => t.Lignes)
                .HasForeignKey(l => l.TransactionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(l => l.Produit)
                .WithMany()
                .HasForeignKey(l => l.ProduitId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(e => e.Quantite).HasPrecision(18, 4);
            entity.Property(e => e.PrixUnitaireApplique).HasPrecision(18, 2);
            entity.Property(e => e.SousTotalLigne).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.Property(e => e.CodeCaissier).HasMaxLength(50);
            entity.Property(e => e.SousTotal).HasPrecision(18, 2);
            entity.Property(e => e.Tps).HasPrecision(18, 2);
            entity.Property(e => e.Tvq).HasPrecision(18, 2);
            entity.Property(e => e.TotalFinal).HasPrecision(18, 2);
            entity.HasOne<Membre>()
                .WithMany()
                .HasForeignKey(e => e.MembreId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Membre>(entity =>
        {
            entity.HasIndex(e => e.NumeroMembre).IsUnique();
            entity.Property(e => e.NumeroMembre).HasMaxLength(50);
            entity.Property(e => e.NomClient).HasMaxLength(200);
        });

        modelBuilder.Entity<Utilisateur>(entity =>
        {
            entity.HasIndex(e => e.CodeEmploye).IsUnique();
            entity.Property(e => e.NomComplet).HasMaxLength(200);
            entity.Property(e => e.CodeEmploye).HasMaxLength(50);
            entity.Property(e => e.MotDePasseHache).HasMaxLength(500);
        });

        modelBuilder.Entity<ConfigurationMagasin>(entity =>
        {
            entity.Property(e => e.TauxTPS).HasPrecision(10, 6);
            entity.Property(e => e.TauxTVQ).HasPrecision(10, 6);
            entity.Property(e => e.NomMagasin).HasMaxLength(200);
            entity.Property(e => e.AdresseMagasin).HasMaxLength(500);
            entity.Property(e => e.CheminSauvegardePDF).HasMaxLength(500);
        });

        modelBuilder.Entity<Rapport>(entity =>
        {
            entity.Property(e => e.TypeRapport).HasMaxLength(50);
            entity.Property(e => e.NomMagasin).HasMaxLength(200);
            entity.Property(e => e.CheminPdf).HasMaxLength(500);
            entity.Property(e => e.ResumeJson).HasMaxLength(8000);
        });

        // Toutes les tables en minuscules (compatible avec les exports MySQL du cégep)
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
            entity.SetTableName(entity.GetTableName()!.ToLower());
    }
}
