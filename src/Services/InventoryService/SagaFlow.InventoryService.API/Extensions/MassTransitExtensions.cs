using MassTransit;

namespace SagaFlow.InventoryService.API.Extensions;

/// <summary>
/// Encapsulates the base MassTransit + RabbitMQ configuration shared across all services.
/// Each service calls this and optionally registers its own consumers via the delegate.
/// </summary>
public static class MassTransitExtensions
{
    public static IServiceCollection AddMassTransitWithRabbitMq(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IBusRegistrationConfigurator>? registerConsumers = null)
    {
        services.AddMassTransit(x =>
        {
            registerConsumers?.Invoke(x);

            x.UsingRabbitMq((ctx, cfg) =>
            {
                var host = configuration["RabbitMQ:Host"] ?? "localhost";
                var username = configuration["RabbitMQ:Username"] ?? "guest";
                var password = configuration["RabbitMQ:Password"] ?? "guest";

                cfg.Host(host, h =>
                {
                    h.Username(username);
                    h.Password(password);
                });

                cfg.UseMessageRetry(r =>
                    r.Intervals(
                        TimeSpan.FromSeconds(1),
                        TimeSpan.FromSeconds(5),
                        TimeSpan.FromSeconds(15)));

                cfg.UseInMemoryOutbox(ctx);

                cfg.ConfigureEndpoints(ctx);
            });
        });

        return services;
    }
}
