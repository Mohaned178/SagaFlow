using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SagaFlow.PaymentService.Infrastructure.Persistence;

namespace SagaFlow.PaymentService.Infrastructure;

public sealed class PaymentDbContextFactory : IDesignTimeDbContextFactory<PaymentDbContext>
{
    public PaymentDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<PaymentDbContext>();

        optionsBuilder.UseSqlServer(
            "Server=localhost,1433;Database=SagaFlow.Payment;User Id=SA;Password=SagaFlow@123;TrustServerCertificate=True",
            sqlOptions => sqlOptions.MigrationsAssembly(
                typeof(PaymentDbContextFactory).Assembly.FullName));

        return new PaymentDbContext(optionsBuilder.Options);
    }
}
