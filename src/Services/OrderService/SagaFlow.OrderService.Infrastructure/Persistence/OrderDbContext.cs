using MassTransit;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;
using SagaFlow.OrderService.Application.Sagas;
using SagaFlow.OrderService.Domain.Entities;
using SagaFlow.OrderService.Infrastructure.Persistence.Mappings;

namespace SagaFlow.OrderService.Infrastructure.Persistence;

public sealed class OrderDbContext : SagaDbContext
{
    public OrderDbContext(DbContextOptions<OrderDbContext> options)
        : base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderHistory> OrderHistories => Set<OrderHistory>();
    public DbSet<OrderSagaState> OrderSagaStates => Set<OrderSagaState>();

    protected override IEnumerable<ISagaClassMap> Configurations
    {
        get { yield return new OrderSagaStateMap(); }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.Property(o => o.CustomerId).IsRequired().HasMaxLength(200);
            entity.Property(o => o.ProductId).IsRequired();
            entity.Property(o => o.Quantity).IsRequired();
            entity.Property(o => o.Amount).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(o => o.ShippingAddress).IsRequired().HasMaxLength(500);
            entity.Property(o => o.State)
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired();
            entity.Property(o => o.CurrentSagaState).IsRequired().HasMaxLength(64);
            entity.Property(o => o.FailureReason).HasMaxLength(500);
            entity.Property(o => o.CreatedAt).IsRequired();
            entity.Property(o => o.UpdatedAt).IsRequired();
            entity.HasIndex(o => o.State);
            entity.HasIndex(o => o.CreatedAt);
        });

        modelBuilder.Entity<OrderHistory>(entity =>
        {
            entity.HasKey(h => h.Id);
            entity.Property(h => h.OrderId).IsRequired();
            entity.Property(h => h.Event).IsRequired().HasMaxLength(200);
            entity.Property(h => h.FromState).IsRequired().HasMaxLength(64);
            entity.Property(h => h.ToState).IsRequired().HasMaxLength(64);
            entity.Property(h => h.IsSuccess).IsRequired();
            entity.Property(h => h.Details).HasMaxLength(1000);
            entity.Property(h => h.Timestamp).IsRequired();
            entity.HasIndex(h => new { h.OrderId, h.Timestamp });
        });
    }
}
