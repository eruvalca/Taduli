# End-to-end tests

The test project uses the centrally pinned `Microsoft.Playwright` package. Its
`InstallPlaywrightChromium` MSBuild target restores and builds the project, then
installs the exact Chromium revision required by that package.

From the repository root, provision Chromium once on a fresh machine:

```text
dotnet msbuild ./tests/Taduli.EndToEndTests/Taduli.EndToEndTests.csproj -t:InstallPlaywrightChromium
```

On a disposable Linux CI host, include the system dependencies as well:

```text
dotnet msbuild ./tests/Taduli.EndToEndTests/Taduli.EndToEndTests.csproj -t:InstallPlaywrightChromium -p:InstallPlaywrightDependencies=true
```

Then run the suite:

```text
dotnet test --project ./tests/Taduli.EndToEndTests/Taduli.EndToEndTests.csproj
```

The installer target is opt-in. Normal `dotnet build` and the solution build do
not download browser binaries. It accepts the standard
`PLAYWRIGHT_BROWSERS_PATH` environment variable for agent or CI-managed caches.
Local installs intentionally do not run package-manager commands. The explicit
`InstallPlaywrightDependencies=true` mode uses Playwright's `--with-deps` option
for disposable CI environments.

The suite requires an available container runtime because its Aspire fixture
starts an ephemeral SQL Server resource and migrates a fresh database.
