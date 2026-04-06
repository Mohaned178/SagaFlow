using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SagaFlow.InventoryService.Infrastructure.Persistence;

namespace SagaFlow.InventoryService.Infrastructure;

/// <summary>
/// Used by the EF Core design-time tools (dotnet ef migrations add) only.
/// This factory uses a hardcoded local connection string so migrations can be generated
/// without needing the full application DI stack or a running SQL Server.
/// NOT used at runtime — the real DbContext is configured in Program.cs.
/// </summary>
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
