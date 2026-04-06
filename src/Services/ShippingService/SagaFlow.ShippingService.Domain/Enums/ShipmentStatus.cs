namespace SagaFlow.ShippingService.Domain.Enums;

/// <summary>
/// Represents the lifecycle state of a shipment within the SagaFlow system.
/// Transitions: Pending → Created | Failed → Cancelled
/// </summary>
public enum ShipmentStatus
{
    /// <summary>Shipment record created but delivery not yet arranged.</summary>
    Pending = 0,

    /// <summary>Shipment successfully created with a tracking number.</summary>
    Created = 1,

    /// <summary>Shipment creation failed (e.g., failure simulation).</summary>
    Failed = 2,

    /// <summary>Shipment was cancelled as part of a Saga compensation step.</summary>
    Cancelled = 3
}
