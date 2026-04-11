namespace SagaFlow.PaymentService.Application.Common.Interfaces;

public interface IFailureSimulationService
{
        bool ShouldFail { get; }

        void SetShouldFail(bool value);
}
