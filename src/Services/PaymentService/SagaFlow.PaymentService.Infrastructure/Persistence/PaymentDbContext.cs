using Microsoft.EntityFrameworkCore;
using SagaFlow.PaymentService.Domain.Entities;
using SagaFlow.PaymentService.Infrastructure.Persistence.Entities;

namespace SagaFlow.PaymentService.Infrastructure.Persistence;

public sealed class PaymentDbContext : DbContext
{
    public PaymentDbContext(DbContextOptions<PaymentDbContext> options) : base(options) { }

    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(p => p.Id);

            entity.HasIndex(p => p.OrderId).IsUnique();

            entity.Property(p => p.OrderId).IsRequired();
            entity.Property(p => p.Amount).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(p => p.Status).IsRequired();
            entity.Property(p => p.CustomerId).IsRequired().HasMaxLength(200);
            entity.Property(p => p.TransactionId).HasMaxLength(100);
            entity.Property(p => p.CreatedAt).IsRequired();
            entity.Property(p => p.UpdatedAt).IsRequired();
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
