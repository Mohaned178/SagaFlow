using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SagaFlow.ShippingService.Application.Common.Interfaces;
using SagaFlow.ShippingService.Domain.Repositories;
using SagaFlow.ShippingService.Infrastructure.Persistence;
using SagaFlow.ShippingService.Infrastructure.Persistence.Repositories;
using SagaFlow.ShippingService.Infrastructure.Services;

namespace SagaFlow.ShippingService.Infrastructure;

/// <summary>
/// Registers all Infrastructure layer services into the DI container.
/// Called from Program.cs — keeps the API project free of infrastructure implementation details.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddShippingInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured. " +
                "Ensure it is set via appsettings.json or environment variable " +
                "'ConnectionStrings__DefaultConnection'.");

        services.AddDbContext<ShippingDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.MigrationsAssembly(typeof(ShippingDbContext).Assembly.FullName);
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null);
            }));

        services.AddScoped<IShipmentRepository, ShipmentRepository>();
        services.AddScoped<IIdempotencyRepository, IdempotencyRepository>();

        services.AddSingleton<IFailureSimulationService, FailureSimulationService>();

        return services;
    }
}
