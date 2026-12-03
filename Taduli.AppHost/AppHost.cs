var builder = DistributedApplication.CreateBuilder(args);

var sqlitePath = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", "Taduli", "Data"));
var sqlite = builder.AddSqlite("sqlite", sqlitePath, "app.db");

builder.AddDotnetProject("taduli", "../Taduli/Taduli.csproj")
    .WithReference(sqlite)
    .WithEnvironment("ConnectionStrings__DefaultConnection", ReferenceExpression.Create($"{sqlite}"))
    .WaitFor(sqlite);

builder.Build().Run();
