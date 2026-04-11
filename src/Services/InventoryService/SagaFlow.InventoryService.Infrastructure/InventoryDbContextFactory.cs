using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SagaFlow.InventoryService.Infrastructure.Persistence;

namespace SagaFlow.InventoryService.Infrastructure;

public sealed class InventoryDbContextFactory : IDesignTimeDbContextFactory<InventoryDbContext>
{
    public InventoryDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<InventoryDbContext>();

        optionsBuilder.UseSqlServer(
            "Server=localhost,1433;Database=SagaFlow.Inventory;User Id=SA;Password=SagaFlow@123;TrustServerCertificate=True",
            sqlOptions => sqlOptions.MigrationsAssembly(
                typeof(InventoryDbContextFactory).Assembly.FullName));

        return new InventoryDbContext(optionsBuilder.Options);
    }
}
