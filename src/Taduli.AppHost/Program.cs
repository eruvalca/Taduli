var builder = DistributedApplication.CreateBuilder(args);

var sqlServer = builder.AddSqlServer("sql")
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent);

var database = sqlServer.AddDatabase("tadulidb");

var taduli = builder.AddDotnetProject("taduli", "../Taduli/Taduli.csproj")
    .WithReference(database)
    .WaitFor(database);

var migrations = taduli.AddEFMigrations("taduli-migrations")
    .RunDatabaseUpdateOnStart();

taduli.WaitForCompletion(migrations);

await builder.Build().RunAsync(CancellationToken.None);
