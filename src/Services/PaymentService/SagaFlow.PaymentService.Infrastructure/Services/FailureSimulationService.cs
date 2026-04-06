using SagaFlow.PaymentService.Application.Common.Interfaces;

namespace SagaFlow.PaymentService.Infrastructure.Services;

/// <summary>
/// Singleton in-memory flag that controls whether ProcessPaymentConsumer should simulate a failure.
///
/// Thread-safety: <see cref="_shouldFail"/> is marked volatile so reads and writes are not
/// reordered or cached by the CPU/JIT across threads in the ASP.NET request pipeline.
/// This is sufficient for a boolean flag — no lock needed.
/// </summary>
public sealed class FailureSimulationService : IFailureSimulationService
{
    private volatile bool _shouldFail;

    public bool ShouldFail => _shouldFail;

    public void SetShouldFail(bool value) => _shouldFail = value;
}
