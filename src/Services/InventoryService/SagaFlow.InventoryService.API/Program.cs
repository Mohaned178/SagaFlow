using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Serilog;
using SagaFlow.InventoryService.API.Extensions;
using SagaFlow.InventoryService.API.Swagger;
using SagaFlow.InventoryService.Application.Consumers;
using SagaFlow.InventoryService.Infrastructure;
using SagaFlow.InventoryService.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration));

builder.Services.AddInventoryInfrastructure(builder.Configuration);

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssemblyContaining<ReserveInventoryConsumer>());

builder.Services.AddMassTransitWithRabbitMq(builder.Configuration, x =>
{
    x.AddConsumer<ReserveInventoryConsumer>();
    x.AddConsumer<ReleaseInventoryConsumer>();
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
        Title = "SagaFlow — Inventory Service",
        Version = "v1",
        Description =
            "Manages product stock levels.\n\n" +
            "**Saga integration:** This service listens for `ReserveInventoryCommand` and `ReleaseInventoryCommand` " +
            "via RabbitMQ and replies with the appropriate events. Stock mutations are idempotent — " +
            "duplicate messages are safely ignored.\n\n" +
            "**Testing tip:** Use `POST /api/products` to create products, then place orders via the Order Service."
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
    var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        logger.LogInformation("Applying database migrations for InventoryService...");
        await db.Database.MigrateAsync();
        logger.LogInformation("Database migrations applied successfully.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Failed to apply database migrations. The service will continue but may not function correctly.");
        throw; // Re-throw in production to prevent a broken service from accepting traffic.
    }
}


app.UseSerilogRequestLogging();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Inventory Service v1");
    options.RoutePrefix = string.Empty;
    options.DocumentTitle = "SagaFlow — Inventory Service";
});

app.MapControllers();
app.MapApplicationHealthChecks();

app.Run();
