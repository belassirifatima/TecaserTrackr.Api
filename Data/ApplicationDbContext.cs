using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TecaserTrackr.Api.Models;

namespace TecaserTrackr.Api.Data;

public class ApplicationDbContext : IdentityDbContext<Personne, IdentityRole<Guid>, Guid>
{
    public DbSet<Projet> Projets { get; set; }
    public DbSet<Tache> Taches { get; set; }
    public DbSet<Pointage> Pointages { get; set; }
    public DbSet<Affectation> Affectations { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ==================== UNICITÉ ====================
        builder.Entity<Projet>()
            .HasIndex(p => p.CodeProjet)
            .IsUnique()
            .HasDatabaseName("IX_Projet_CodeProjet");

        builder.Entity<Personne>()
            .HasIndex(p => p.Email)
            .IsUnique()
            .HasDatabaseName("IX_Personne_Email");

        // ==================== INDEX DE PERFORMANCE ====================
        
        // Index pour recherche de pointages par personne et date
        builder.Entity<Pointage>()
            .HasIndex(p => new { p.PersonneId, p.Date })
            .HasDatabaseName("IX_Pointage_PersonneId_Date");

        // Index pour recherche de pointages par projet
        builder.Entity<Pointage>()
            .HasIndex(p => p.ProjetId)
            .HasDatabaseName("IX_Pointage_ProjetId");

        // Index pour recherche de pointages par tâche
        builder.Entity<Pointage>()
            .HasIndex(p => p.TacheId)
            .HasDatabaseName("IX_Pointage_TacheId");

        // Index pour recherche de pointages par date
        builder.Entity<Pointage>()
            .HasIndex(p => p.Date)
            .HasDatabaseName("IX_Pointage_Date");

        // Index unique pour éviter affectations en double
        builder.Entity<Affectation>()
            .HasIndex(a => new { a.PersonneId, a.ProjetId })
            .IsUnique()
            .HasDatabaseName("IX_Affectation_PersonneId_ProjetId");

        // Index pour recherche d'audit logs par utilisateur
        builder.Entity<AuditLog>()
            .HasIndex(a => a.UserId)
            .HasDatabaseName("IX_AuditLog_UserId");

        // Index pour recherche d'audit logs par date
        builder.Entity<AuditLog>()
            .HasIndex(a => a.Timestamp)
            .HasDatabaseName("IX_AuditLog_Timestamp");

        // Index unique pour refresh tokens
        builder.Entity<RefreshToken>()
            .HasIndex(rt => rt.Token)
            .IsUnique()
            .HasDatabaseName("IX_RefreshToken_Token");

        // Index pour recherche de refresh tokens par utilisateur
        builder.Entity<RefreshToken>()
            .HasIndex(rt => rt.UserId)
            .HasDatabaseName("IX_RefreshToken_UserId");

        // Index pour tâches par projet
        builder.Entity<Tache>()
            .HasIndex(t => t.ProjetId)
            .HasDatabaseName("IX_Tache_ProjetId");

        // ==================== RELATIONS ====================
        
        // Affectation
        builder.Entity<Affectation>()
            .HasKey(a => a.Id);

        builder.Entity<Affectation>()
            .HasOne(a => a.Personne)
            .WithMany(p => p.Affectations)
            .HasForeignKey(a => a.PersonneId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Affectation>()
            .HasOne(a => a.Projet)
            .WithMany(pr => pr.Affectations)
            .HasForeignKey(a => a.ProjetId)
            .OnDelete(DeleteBehavior.Restrict);

        // RefreshToken
        builder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.Token).IsRequired().HasMaxLength(500);
            entity.Property(e => e.IssuedAt).IsRequired();
            entity.Property(e => e.ExpiresAt).IsRequired();
            entity.Property(e => e.IsRevoked).IsRequired().HasDefaultValue(false);
            
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Pointage - Relations avec cascade delete approprié
        builder.Entity<Pointage>()
            .HasOne(p => p.Projet)
            .WithMany(pr => pr.Pointages)
            .HasForeignKey(p => p.ProjetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Pointage>()
            .HasOne(p => p.Tache)
            .WithMany(t => t.Pointages)
            .HasForeignKey(p => p.TacheId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Pointage>()
            .HasOne(p => p.Personne)
            .WithMany(pe => pe.Pointages)
            .HasForeignKey(p => p.PersonneId)
            .OnDelete(DeleteBehavior.Restrict);

        // Tache - Cascade delete si projet supprimé
        builder.Entity<Tache>()
            .HasOne(t => t.Projet)
            .WithMany(p => p.Taches)
            .HasForeignKey(t => t.ProjetId)
            .OnDelete(DeleteBehavior.Cascade);

        // ==================== VALEURS PAR DÉFAUT ====================
        
        builder.Entity<Personne>()
            .Property(p => p.MustChangePassword)
            .HasDefaultValue(true);

        builder.Entity<Personne>()
            .Property(p => p.IsActive)
            .HasDefaultValue(true);

        // AuditLog
        builder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.Action).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Timestamp).IsRequired();
            entity.Property(e => e.Details).HasMaxLength(2000);
        });
    }
}