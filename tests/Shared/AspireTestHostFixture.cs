using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using Aspire.Hosting.Testing;

namespace Taduli.Testing;

[SuppressMessage(
    "Maintainability",
    "CA1515:Consider making public types internal",
    Justification = "xUnit collection fixtures require a public fixture type.")]
public sealed class AspireTestHostFixture : IAsyncLifetime
{
    private DistributedApplication? _application;

    public const string SignInPath = "/__testing/sign-in";

    public const string SignInTokenHeaderName = "X-Taduli-Automated-Testing-Token";

    public string SignInToken { get; } =
        Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    public int SqlServerMountCount { get; private set; }

    private DistributedApplication Application =>
        _application ?? throw new InvalidOperationException(
            "The Aspire test host has not been initialized.");

    public async ValueTask InitializeAsync()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));

        var builder = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.Taduli_AppHost>(
                [
                    "--environment=AutomatedTesting",
                    "UsePersistentSqlVolume=false",
                ],
                timeout.Token);

        SqlServerMountCount = builder.Resources
            .Single(static resource => string.Equals(
                resource.Name,
                "sql",
                StringComparison.Ordinal))
            .Annotations
            .OfType<ContainerMountAnnotation>()
            .Count();

        var taduli = builder.CreateResourceBuilder<DotnetProjectResource>("taduli");
        var database = builder.CreateResourceBuilder<SqlServerDatabaseResource>("tadulidb");
        taduli
            .WithEnvironment("ASPNETCORE_ENVIRONMENT", "AutomatedTesting")
            .WithEnvironment("ConnectionStrings__tadulidb", database)
            .WithEnvironment(
                "AutomatedTesting__HttpPort",
                taduli.GetEndpoint("http").Property(EndpointProperty.Port))
            .WithEnvironment("AutomatedTesting__SignInToken", SignInToken);

        _application = await builder.BuildAsync(timeout.Token);
        await _application.StartAsync(timeout.Token);

        await _application.ResourceNotifications.WaitForResourceAsync(
            "taduli-migrations",
            KnownResourceStates.Finished,
            timeout.Token);
        await _application.ResourceNotifications.WaitForResourceHealthyAsync(
            "taduli",
            timeout.Token);
    }

    public async ValueTask DisposeAsync()
    {
        if (_application is not null)
        {
            await _application.DisposeAsync();
        }
    }

    [SuppressMessage(
        "Reliability",
        "CA2000:Dispose objects before losing scope",
        Justification = "The returned HttpClient owns and disposes the handler.")]
    public HttpClient CreateHttpClient(bool allowAutoRedirect = true)
    {
        var handler = new SocketsHttpHandler
        {
            UseCookies = true,
            AllowAutoRedirect = allowAutoRedirect,
        };

        var client = new HttpClient(handler, disposeHandler: true)
        {
            BaseAddress = Application.GetEndpoint("taduli", "http"),
            Timeout = TimeSpan.FromSeconds(30),
        };
        return client;
    }

    public async Task<string> GetConnectionStringAsync(
        CancellationToken cancellationToken)
    {
        var connectionString = await Application.GetConnectionStringAsync(
            "tadulidb",
            cancellationToken);

        return connectionString ?? throw new InvalidOperationException(
            "The 'tadulidb' connection string is unavailable.");
    }

}
