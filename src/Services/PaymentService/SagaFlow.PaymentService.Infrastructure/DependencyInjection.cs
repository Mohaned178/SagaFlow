using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SagaFlow.PaymentService.Application.Common.Interfaces;
using SagaFlow.PaymentService.Domain.Repositories;
using SagaFlow.PaymentService.Infrastructure.Persistence;
using SagaFlow.PaymentService.Infrastructure.Persistence.Repositories;
using SagaFlow.PaymentService.Infrastructure.Services;

namespace SagaFlow.PaymentService.Infrastructure;

/// <summary>
/// Registers all Infrastructure layer services into the DI container.
/// Called from Program.cs — keeps the API project free of infrastructure implementation details.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddPaymentInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured. " +
                "Ensure it is set via appsettings.json or environment variable " +
                "'ConnectionStrings__DefaultConnection'.");

        services.AddDbContext<PaymentDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.MigrationsAssembly(typeof(PaymentDbContext).Assembly.FullName);
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null);
            }));

        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IIdempotencyRepository, IdempotencyRepository>();

        services.AddSingleton<IFailureSimulationService, FailureSimulationService>();

        return services;
    }
}
