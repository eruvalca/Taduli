using Microsoft.EntityFrameworkCore;
using Taduli.Data;
using Taduli.Testing;

namespace Taduli.IntegrationTests;

[Collection(AspireTestHostDefinition.Name)]
public sealed class ApplicationBootstrapTests(AspireTestHostFixture fixture)
{
    [Fact]
    public async Task FreshEphemeralDatabaseHasAllMigrationsApplied()
    {
        var connectionString = await fixture.GetConnectionStringAsync(
            TestContext.Current.CancellationToken);
        await using var dbContext = CreateDbContext(connectionString);

        var appliedMigrations = await dbContext.Database.GetAppliedMigrationsAsync(
            TestContext.Current.CancellationToken);
        var pendingMigrations = await dbContext.Database.GetPendingMigrationsAsync(
            TestContext.Current.CancellationToken);

        fixture.SqlServerMountCount.ShouldBe(0);
        appliedMigrations.ShouldContain(
            static migration => migration.StartsWith(
                "20261205152052_InitialSchema",
                StringComparison.Ordinal));
        pendingMigrations.ShouldBeEmpty();
    }

    private static ApplicationDbContext CreateDbContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new ApplicationDbContext(options);
    }
}
