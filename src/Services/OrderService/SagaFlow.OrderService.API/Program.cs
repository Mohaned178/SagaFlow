using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Serilog;
using SagaFlow.OrderService.API.Extensions;
using SagaFlow.OrderService.API.Swagger;
using SagaFlow.OrderService.Application.Sagas;
using SagaFlow.OrderService.Infrastructure;
using SagaFlow.OrderService.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration));

builder.Services.AddOrderInfrastructure(builder.Configuration);
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssemblyContaining<OrderStateMachine>());

builder.Services.AddMassTransitWithRabbitMq(builder.Configuration, x =>
{
    x.AddSagaStateMachine<OrderStateMachine, OrderSagaState>()
        .EntityFrameworkRepository(r =>
        {
            r.ConcurrencyMode = ConcurrencyMode.Optimistic;
            r.ExistingDbContext<OrderDbContext>();
        });
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlPath = Path.Combine(
        AppContext.BaseDirectory,
        $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml");

    options.SwaggerDoc("v1", new()
    {
        Title = "SagaFlow — Order Service",
        Version = "v1",
        Description =
            "Saga orchestrator. Manages the full order lifecycle across Inventory, Payment, and Shipping services.\n\n" +
            "Supports full saga history, state filtering, and manual cancellation with compensation."
    });
    options.EnableAnnotations();
    options.DescribeAllParametersInCamelCase();
    options.OperationFilter<RequestExampleOperationFilter>();

    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
});

builder.Services.AddApplicationHealthChecks();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        logger.LogInformation("Applying database migrations for OrderService...");
        await db.Database.MigrateAsync();
        logger.LogInformation("Database migrations applied successfully.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Failed to apply database migrations. The service will continue but may not function correctly.");
        throw;
    }
}

app.UseSerilogRequestLogging();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Order Service v1");
    options.RoutePrefix = string.Empty;
    options.DocumentTitle = "SagaFlow — Order Service";
});

app.MapControllers();
app.MapApplicationHealthChecks();

app.Run();
