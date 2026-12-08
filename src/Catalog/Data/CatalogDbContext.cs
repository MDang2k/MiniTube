using Microsoft.EntityFrameworkCore;

namespace MiniTube.Catalog.Data;

/// <summary>Catalog's database (catalog_db). Only Catalog reads or writes it.</summary>
public class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public DbSet<Video> Videos => Set<Video>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Video>(video =>
        {
            video.Property(v => v.Title).HasMaxLength(Video.TitleMaxLength);
            video.Property(v => v.Description).HasMaxLength(Video.DescriptionMaxLength);
            video.Property(v => v.OwnerName).HasMaxLength(50);
            video.Property(v => v.Status).HasConversion<string>().HasMaxLength(20);
            video.Property(v => v.Error).HasMaxLength(1000);

            // The two list queries: public Ready videos newest first, and one Owner's videos.
            video.HasIndex(v => new { v.Status, v.CreatedAt });
            video.HasIndex(v => v.OwnerId);
        });
    }
}
