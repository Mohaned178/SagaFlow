using SagaFlow.ShippingService.Domain.Enums;

namespace SagaFlow.ShippingService.Domain.Entities;

/// <summary>
/// Aggregate root representing a shipment attempt within the SagaFlow order saga.
/// All state transitions go through domain methods to maintain invariants.
/// </summary>
public sealed class Shipment
{
    public Guid Id { get; private set; }

    /// <summary>The order this shipment is associated with. Globally unique per saga instance.</summary>
    public Guid OrderId { get; private set; }

    public string CustomerId { get; private set; } = string.Empty;

    public string Address { get; private set; } = string.Empty;

    public ShipmentStatus Status { get; private set; }

    /// <summary>
    /// Generated tracking number assigned when the shipment is successfully created.
    /// Null for Pending, Failed, or Cancelled shipments.
    /// </summary>
    public string? TrackingNumber { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Shipment() { }

    /// <summary>
    /// Creates a new shipment in the Pending state.
    /// </summary>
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

    /// <summary>
    /// Marks the shipment as successfully created with a generated tracking number.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown if the shipment is not in Pending state.</exception>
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

    /// <summary>
    /// Marks the shipment as failed.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown if the shipment is not in Pending state.</exception>
    public void MarkFailed()
    {
        if (Status != ShipmentStatus.Pending)
            throw new InvalidOperationException(
                $"Cannot fail shipment {Id}: current status is {Status}. Only Pending shipments can be failed.");

        Status = ShipmentStatus.Failed;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Marks the shipment as cancelled. Called by the Saga compensation path.
    /// Only Created shipments can be cancelled.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown if the shipment has not been created.</exception>
    public void MarkCancelled()
    {
        if (Status != ShipmentStatus.Created)
            throw new InvalidOperationException(
                $"Cannot cancel shipment {Id}: current status is {Status}. Only Created shipments can be cancelled.");

        Status = ShipmentStatus.Cancelled;
        UpdatedAt = DateTime.UtcNow;
    }
}
