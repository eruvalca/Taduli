using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

namespace Taduli.UnitTests;

public sealed class ServiceDefaultsTests
{
    [Fact]
    public async Task AddServiceDefaultsRegistersHealthyLivenessCheck()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.AddServiceDefaults();
        using var host = builder.Build();

        var healthChecks = host.Services.GetRequiredService<HealthCheckService>();
        var report = await healthChecks.CheckHealthAsync(
            static registration => registration.Tags.Contains("live"),
            TestContext.Current.CancellationToken);

        report.Status.ShouldBe(HealthStatus.Healthy);
        var entry = report.Entries.ShouldHaveSingleItem();
        entry.Key.ShouldBe("self");
        entry.Value.Status.ShouldBe(HealthStatus.Healthy);
    }
}
