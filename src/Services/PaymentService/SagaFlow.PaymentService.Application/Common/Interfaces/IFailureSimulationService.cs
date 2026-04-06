namespace SagaFlow.PaymentService.Application.Common.Interfaces;

/// <summary>
/// In-memory toggle that controls whether ProcessPaymentConsumer simulates a payment failure.
/// 
/// Design rationale: using a singleton service (rather than reading from config every time)
/// gives us a runtime-mutable flag that survives across requests within the same process.
/// The OrderService saga can trigger failure paths for demo/testing without restarting the service.
/// 
/// Thread-safety: reads and writes are done via Interlocked / volatile to avoid torn reads
/// in a multi-threaded ASP.NET request pipeline.
/// </summary>
public interface IFailureSimulationService
{
    /// <summary>Returns true if ProcessPaymentConsumer should simulate a failure.</summary>
    bool ShouldFail { get; }

    /// <summary>Sets the failure simulation flag.</summary>
    void SetShouldFail(bool value);
}
