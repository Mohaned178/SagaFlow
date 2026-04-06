namespace SagaFlow.OrderService.Application.DTOs;

public record OrderHistoryDto(
    string Event,
    string FromState,
    string ToState,
    bool IsSuccess,
    string? Details,
    DateTime Timestamp);
