using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SagaFlow.ShippingService.Infrastructure.Persistence;

namespace SagaFlow.ShippingService.Infrastructure;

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
