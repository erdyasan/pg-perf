using Microsoft.EntityFrameworkCore;
using PgPerf.Domain;

namespace PgPerf.Infrastructure;

public class PgPerfDbContext : DbContext
{
    public DbSet<Document> Documents => Set<Document>();

    private readonly string _connectionString;

    public PgPerfDbContext(string connectionString)
    {
        _connectionString = connectionString;
    }

    public PgPerfDbContext()
    {
        _connectionString = "Host=localhost;Port=5433;Database=pgperf;Username=postgres;Password=perf;Include Error Detail=true";
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseNpgsql(_connectionString);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Document>(entity =>
        {
            entity.ToTable("documents");
            entity.Property(e => e.LongColumn).HasColumnType("bigint");
            entity.Property(e => e.TextColumn).HasColumnType("text");
            entity.Property(e => e.Description).HasColumnType("text");
        });
    }
}
