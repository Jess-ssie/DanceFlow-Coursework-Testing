using DanceFlow.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace DanceFlow.Web.Data;

public class DanceFlowDbContext(DbContextOptions<DanceFlowDbContext> options) : DbContext(options)
{
    public DbSet<Competition> Competitions => Set<Competition>();
    public DbSet<Dancer> Dancers => Set<Dancer>();
    public DbSet<Registration> Registrations => Set<Registration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Dancer>(entity =>
        {
            entity.Property(d => d.Name).HasMaxLength(100);
            entity.Property(d => d.Club).HasMaxLength(100);
        });

        modelBuilder.Entity<Competition>(entity =>
        {
            entity.Property(c => c.Name).HasMaxLength(100);
            entity.Property(c => c.Location).HasMaxLength(100);
        });

        modelBuilder.Entity<Registration>()
            .HasOne<Competition>()
            .WithMany()
            .HasForeignKey(r => r.CompetitionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Registration>()
            .HasOne<Dancer>()
            .WithMany()
            .HasForeignKey(r => r.DancerId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Registration>()
            .HasIndex(r => new { r.CompetitionId, r.DancerId })
            .IsUnique();
    }
}
