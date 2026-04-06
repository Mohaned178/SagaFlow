using SagaFlow.ShippingService.Application.Common.Interfaces;

namespace SagaFlow.ShippingService.Infrastructure.Services;

/// <summary>
/// Singleton in-memory flag that controls whether CreateShipmentConsumer should simulate a failure.
///
/// Thread-safety: <see cref="_shouldFail"/> is marked volatile so reads and writes are not
/// reordered or cached by the CPU/JIT across threads in the ASP.NET request pipeline.
/// A boolean write is always atomic on all modern processors, so volatile is sufficient.
/// </summary>
public sealed class FailureSimulationService : IFailureSimulationService
{
    private volatile bool _shouldFail;

    public bool ShouldFail => _shouldFail;

    public void SetShouldFail(bool value) => _shouldFail = value;
}
