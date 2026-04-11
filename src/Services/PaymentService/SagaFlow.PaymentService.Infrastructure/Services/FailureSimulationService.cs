using SagaFlow.PaymentService.Application.Common.Interfaces;

namespace SagaFlow.PaymentService.Infrastructure.Services;

public sealed class FailureSimulationService : IFailureSimulationService
{
    private volatile bool _shouldFail;

    public bool ShouldFail => _shouldFail;

    public void SetShouldFail(bool value) => _shouldFail = value;
}
