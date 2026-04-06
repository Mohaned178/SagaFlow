using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SagaFlow.OrderService.Application.Sagas;

namespace SagaFlow.OrderService.Infrastructure.Persistence.Mappings;

public sealed class OrderSagaStateMap : SagaClassMap<OrderSagaState>
{
    protected override void Configure(EntityTypeBuilder<OrderSagaState> entity, ModelBuilder model)
    {
        entity.ToTable("OrderSagaStates");

        entity.Property(x => x.CurrentState).HasMaxLength(64).IsRequired();
        entity.Property(x => x.Amount).HasColumnType("decimal(18,2)");
        entity.Property(x => x.CustomerId).HasMaxLength(200).IsRequired();
        entity.Property(x => x.ShippingAddress).HasMaxLength(500).IsRequired();
        entity.Property(x => x.FailureReason).HasMaxLength(500);
        entity.Property(x => x.TransactionId).HasMaxLength(100);
        entity.Property(x => x.TrackingNumber).HasMaxLength(100);
        entity.Property(x => x.CreatedAt).IsRequired();
        entity.Property(x => x.UpdatedAt).IsRequired();
        entity.Property(x => x.RowVersion).IsRowVersion();
    }
}
