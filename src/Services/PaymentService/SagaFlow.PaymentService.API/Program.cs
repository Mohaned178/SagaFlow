using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Serilog;
using SagaFlow.PaymentService.API.Extensions;
using SagaFlow.PaymentService.API.Swagger;
using SagaFlow.PaymentService.Application.Consumers;
using SagaFlow.PaymentService.Infrastructure;
using SagaFlow.PaymentService.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration));

builder.Services.AddPaymentInfrastructure(builder.Configuration);

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssemblyContaining<ProcessPaymentConsumer>());

builder.Services.AddMassTransitWithRabbitMq(builder.Configuration, x =>
{
    x.AddConsumer<ProcessPaymentConsumer>();
    x.AddConsumer<RefundPaymentConsumer>();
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
        Title = "SagaFlow — Payment Service",
        Version = "v1",
        Description = "Simulates payment processing. Consumes ProcessPayment and RefundPayment commands. Exposes a failure simulation toggle for Saga compensation demos."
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
    var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        logger.LogInformation("Applying database migrations for PaymentService...");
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
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Payment Service v1");
    options.RoutePrefix = string.Empty;
    options.DocumentTitle = "SagaFlow — Payment Service";
});

app.MapControllers();
app.MapApplicationHealthChecks();

app.Run();
