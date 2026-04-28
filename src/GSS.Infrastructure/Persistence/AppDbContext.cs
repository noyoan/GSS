using GSS.Domain.Entities;
using GSS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace GSS.Infrastructure.Persistence;
public sealed class AppDbContext : DbContext
{
    public DbSet<Session> Sessions { get; set; } = null!;

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Session>(b =>
        {
            b.ToTable("sessions");
            b.HasKey(x => x.Id);
            b.Property(x => x.PlayerId).IsRequired();
            b.Property(x => x.GameId).IsRequired();
            b.Property(x => x.CorrelationId).IsRequired();
            b.Property(x => x.Status).HasConversion<int>();
            b.Property(x => x.StartedAtUtc).IsRequired();
            b.Property(x => x.LastModifiedAtUtc).IsRequired();

            b.HasIndex(x => new { x.PlayerId, x.GameId, x.Status })
                .HasDatabaseName("ix_sessions_player_game_status")
                .IsUnique();
        });
    }
}
