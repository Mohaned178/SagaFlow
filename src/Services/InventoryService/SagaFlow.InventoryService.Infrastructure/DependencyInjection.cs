using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SagaFlow.InventoryService.Application.Common.Interfaces;
using SagaFlow.InventoryService.Domain.Repositories;
using SagaFlow.InventoryService.Infrastructure.Persistence;
using SagaFlow.InventoryService.Infrastructure.Persistence.Repositories;

namespace SagaFlow.InventoryService.Infrastructure;

/// <summary>
/// Registers all Infrastructure layer services into the DI container.
/// Called from Program.cs — keeps the API project free of infrastructure implementation details.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInventoryInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured. " +
                "Ensure it is set via appsettings.json or environment variable " +
                "'ConnectionStrings__DefaultConnection'.");

        services.AddDbContext<InventoryDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.MigrationsAssembly(typeof(InventoryDbContext).Assembly.FullName);
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null);
            }));

        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IIdempotencyRepository, IdempotencyRepository>();

        return services;
    }
}
