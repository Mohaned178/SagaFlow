using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SagaFlow.ShippingService.Infrastructure.Persistence;

namespace SagaFlow.ShippingService.Infrastructure;

/// <summary>
/// Used by the EF Core design-time tools (dotnet ef migrations add) only.
/// This factory uses a hardcoded local connection string so migrations can be generated
/// without needing the full application DI stack or a running SQL Server.
/// NOT used at runtime — the real DbContext is configured in Program.cs via DependencyInjection.cs.
/// </summary>
public sealed class ShippingDbContextFactory : IDesignTimeDbContextFactory<ShippingDbContext>
{
    public ShippingDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ShippingDbContext>();

        optionsBuilder.UseSqlServer(
            "Server=localhost,1433;Database=SagaFlow.Shipping;User Id=SA;Password=SagaFlow@123;TrustServerCertificate=True",
            sqlOptions => sqlOptions.MigrationsAssembly(
                typeof(ShippingDbContextFactory).Assembly.FullName));

        return new ShippingDbContext(optionsBuilder.Options);
    }
}
