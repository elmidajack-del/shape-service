using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace WebApplication3.Features.Shapes;

public sealed class ShapesDbContext(DbContextOptions<ShapesDbContext> options) : DbContext(options)
{

    public DbSet<ShapeEntity> Shapes => Set<ShapeEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {    
        var dateTimeOffsetConverter = new ValueConverter<DateTimeOffset, string>(
            v => v.UtcDateTime.ToString("O"),
            v => DateTimeOffset.Parse(v, null, System.Globalization.DateTimeStyles.RoundtripKind));

        modelBuilder.Entity<ShapeEntity>(entity =>
        {
            entity.ToTable("Shapes");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasMaxLength(32);
            entity.Property(e => e.Name).HasMaxLength(120).IsRequired();
            entity.Property(e => e.Sha256).HasMaxLength(64).IsRequired();
            entity.Property(e => e.StorageKey).HasMaxLength(260).IsRequired();
            entity.HasIndex(e => e.Sha256).IsUnique();
            modelBuilder.Entity<ShapeEntity>()
    .Property(e => e.CreatedAt)
    .HasConversion(dateTimeOffsetConverter);
        });
    }
}