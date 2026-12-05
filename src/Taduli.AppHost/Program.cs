using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);
var isAutomatedTesting = string.Equals(
    builder.Environment.EnvironmentName,
    "AutomatedTesting",
    StringComparison.Ordinal);

var sqlServer = builder.AddSqlServer("sql");
if (builder.Configuration.GetValue(
    key: "UsePersistentSqlVolume",
    defaultValue: true))
{
    sqlServer
        .WithDataVolume()
        .WithLifetime(ContainerLifetime.Persistent);
}

var database = sqlServer.AddDatabase("tadulidb");

#pragma warning disable ASPIREBROWSERLOGS001
var taduli = builder.AddDotnetProject(
    "taduli",
    "../Taduli/Taduli.csproj",
    options => options.ExcludeLaunchProfile = isAutomatedTesting)
    .WithReference(database)
    .WithBrowserLogs(browser: "msedge", userDataMode: BrowserUserDataMode.Isolated)
    .WaitFor(database);
#pragma warning restore ASPIREBROWSERLOGS001

if (isAutomatedTesting)
{
    taduli
        .WithEnvironment("ASPNETCORE_ENVIRONMENT", "AutomatedTesting")
        .WithEnvironment("ConnectionStrings__tadulidb", database)
        .WithHttpEndpoint(
            name: "http",
            isProxied: false)
        .WithHttpHealthCheck("/alive", endpointName: "http");
}
else
{
    var microsoftClientId = builder.AddParameter("microsoft-client-id")
        .WithDescription("Microsoft app registration client ID.");

    var microsoftClientSecret = builder.AddParameter("microsoft-client-secret", secret: true)
        .WithDescription("Microsoft app registration client secret.");

    taduli
        .WithEnvironment("Authentication__Microsoft__ClientId", microsoftClientId)
        .WithEnvironment("Authentication__Microsoft__ClientSecret", microsoftClientSecret);
}

var migrations = taduli.AddEFMigrations("taduli-migrations")
    .WithReference(database)
    .WaitFor(database)
    .RunDatabaseUpdateOnStart();

taduli.WaitForCompletion(migrations);

await builder.Build().RunAsync(CancellationToken.None);
