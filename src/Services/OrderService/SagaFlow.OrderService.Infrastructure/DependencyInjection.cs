using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SagaFlow.OrderService.Application.Abstractions;
using SagaFlow.OrderService.Domain.Repositories;
using SagaFlow.OrderService.Infrastructure.Persistence;
using SagaFlow.OrderService.Infrastructure.Persistence.Repositories;

namespace SagaFlow.OrderService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddOrderInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured. " +
                "Ensure it is set via appsettings.json or environment variable " +
                "'ConnectionStrings__DefaultConnection'.");

        services.AddDbContext<OrderDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.MigrationsAssembly(typeof(OrderDbContext).Assembly.FullName);
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null);
            })
            .ConfigureWarnings(warnings =>
                warnings.Ignore(RelationalEventId.PendingModelChangesWarning)));

        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderSagaPersistence, OrderSagaPersistence>();

        return services;
    }
}
