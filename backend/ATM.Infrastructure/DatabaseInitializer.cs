using ATM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ATM.Infrastructure;

public static class DatabaseInitializer
{
    // Applies pending migrations, which also seed the predefined accounts.
    // Existing data is never reset. A production deployment would run
    // migrations as a separate deployment step instead.
    public static async Task MigrateDatabaseAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        // The EF tools build the host to inspect the model and must not
        // modify the database as a side effect.
        if (EF.IsDesignTime)
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<ATMDbContext>();

        await dbContext.Database.MigrateAsync(cancellationToken);
    }
}
