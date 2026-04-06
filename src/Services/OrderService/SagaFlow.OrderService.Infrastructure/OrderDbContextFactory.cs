using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SagaFlow.OrderService.Infrastructure.Persistence;

namespace SagaFlow.OrderService.Infrastructure;

public sealed class OrderDbContextFactory : IDesignTimeDbContextFactory<OrderDbContext>
{
    public OrderDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<OrderDbContext>();

        optionsBuilder.UseSqlServer(
            "Server=localhost,1433;Database=SagaFlow.Orders;User Id=SA;Password=SagaFlow@123;TrustServerCertificate=True",
            sqlOptions => sqlOptions.MigrationsAssembly(
                typeof(OrderDbContextFactory).Assembly.FullName));

        return new OrderDbContext(optionsBuilder.Options);
    }
}
