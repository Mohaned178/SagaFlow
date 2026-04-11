using SagaFlow.ShippingService.Domain.Enums;

namespace SagaFlow.ShippingService.Domain.Entities;

public sealed class Shipment
{
    public Guid Id { get; private set; }

        public Guid OrderId { get; private set; }

    public string CustomerId { get; private set; } = string.Empty;

    public string Address { get; private set; } = string.Empty;

    public ShipmentStatus Status { get; private set; }

        public string? TrackingNumber { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Shipment() { }

        public static Shipment Create(Guid orderId, string customerId, string address)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(address);

        return new Shipment
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            CustomerId = customerId.Trim(),
            Address = address.Trim(),
            Status = ShipmentStatus.Pending,
            TrackingNumber = null,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

        public void MarkCreated(string trackingNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(trackingNumber);

        if (Status != ShipmentStatus.Pending)
            throw new InvalidOperationException(
                $"Cannot create shipment {Id}: current status is {Status}. Only Pending shipments can be created.");

        TrackingNumber = trackingNumber;
        Status = ShipmentStatus.Created;
        UpdatedAt = DateTime.UtcNow;
    }

        public void MarkFailed()
    {
        if (Status != ShipmentStatus.Pending)
            throw new InvalidOperationException(
                $"Cannot fail shipment {Id}: current status is {Status}. Only Pending shipments can be failed.");

        Status = ShipmentStatus.Failed;
        UpdatedAt = DateTime.UtcNow;
    }

        public void MarkCancelled()
    {
        if (Status != ShipmentStatus.Created)
            throw new InvalidOperationException(
                $"Cannot cancel shipment {Id}: current status is {Status}. Only Created shipments can be cancelled.");

        Status = ShipmentStatus.Cancelled;
        UpdatedAt = DateTime.UtcNow;
    }
}
