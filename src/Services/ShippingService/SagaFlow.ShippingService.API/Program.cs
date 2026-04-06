using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Serilog;
using SagaFlow.ShippingService.API.Extensions;
using SagaFlow.ShippingService.API.Swagger;
using SagaFlow.ShippingService.Application.Consumers;
using SagaFlow.ShippingService.Infrastructure;
using SagaFlow.ShippingService.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration));

builder.Services.AddShippingInfrastructure(builder.Configuration);

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssemblyContaining<CreateShipmentConsumer>());

builder.Services.AddMassTransitWithRabbitMq(builder.Configuration, x =>
{
    x.AddConsumer<CreateShipmentConsumer>();
    x.AddConsumer<CancelShipmentConsumer>();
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
        Title = "SagaFlow — Shipping Service",
        Version = "v1",
        Description =
            "Manages shipment creation and tracking.\n\n" +
            "**Saga integration:** This service listens for `CreateShipmentCommand` and `CancelShipmentCommand` " +
            "via RabbitMQ. Shipment creation is idempotent — duplicate messages are safely ignored.\n\n" +
            "**Failure simulation:** Use `POST /api/shipments/simulate-failure` to trigger the Saga's " +
            "most complex 2-step compensation chain: RefundPayment → ReleaseInventory → Cancel Order."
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
    var db = scope.ServiceProvider.GetRequiredService<ShippingDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        logger.LogInformation("Applying database migrations for ShippingService...");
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
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Shipping Service v1");
    options.RoutePrefix = string.Empty;
    options.DocumentTitle = "SagaFlow — Shipping Service";
});

app.MapControllers();
app.MapApplicationHealthChecks();

app.Run();
