using Microsoft.EntityFrameworkCore;
using SagaFlow.ShippingService.Domain.Entities;
using SagaFlow.ShippingService.Infrastructure.Persistence.Entities;

namespace SagaFlow.ShippingService.Infrastructure.Persistence;

public sealed class ShippingDbContext : DbContext
{
    public ShippingDbContext(DbContextOptions<ShippingDbContext> options) : base(options) { }

    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Shipment>(entity =>
        {
            entity.HasKey(s => s.Id);

            entity.HasIndex(s => s.OrderId).IsUnique();

            entity.Property(s => s.OrderId).IsRequired();
            entity.Property(s => s.CustomerId).IsRequired().HasMaxLength(200);
            entity.Property(s => s.Address).IsRequired().HasMaxLength(500);
            entity.Property(s => s.Status).IsRequired();
            entity.Property(s => s.TrackingNumber).HasMaxLength(100);
            entity.Property(s => s.CreatedAt).IsRequired();
            entity.Property(s => s.UpdatedAt).IsRequired();
        });

        modelBuilder.Entity<IdempotencyRecord>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.HasIndex(r => r.Key).IsUnique();
            entity.Property(r => r.Key).IsRequired().HasMaxLength(500);
            entity.Property(r => r.ProcessedAt).IsRequired();
        });
    }
}
