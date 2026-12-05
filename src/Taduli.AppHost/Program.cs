var builder = DistributedApplication.CreateBuilder(args);

var sqlServer = builder.AddSqlServer("sql")
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent);

var database = sqlServer.AddDatabase("tadulidb");

var microsoftClientId = builder.AddParameter("microsoft-client-id")
    .WithDescription("Microsoft app registration client ID.");

var microsoftClientSecret = builder.AddParameter("microsoft-client-secret", secret: true)
    .WithDescription("Microsoft app registration client secret.");

#pragma warning disable ASPIREBROWSERLOGS001
var taduli = builder.AddDotnetProject("taduli", "../Taduli/Taduli.csproj")
    .WithEnvironment("Authentication__Microsoft__ClientId", microsoftClientId)
    .WithEnvironment("Authentication__Microsoft__ClientSecret", microsoftClientSecret)
    .WithReference(database)
    .WithBrowserLogs(browser: "msedge", userDataMode: BrowserUserDataMode.Isolated)
    .WaitFor(database);
#pragma warning restore ASPIREBROWSERLOGS001

var migrations = taduli.AddEFMigrations("taduli-migrations")
    .RunDatabaseUpdateOnStart();

taduli.WaitForCompletion(migrations);

await builder.Build().RunAsync(CancellationToken.None);
