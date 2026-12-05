using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Taduli.Features.Account;

namespace Taduli.UnitTests;

public sealed class AutomatedTestingEndpointTests
{
    [Theory]
    [InlineData("Production", false)]
    [InlineData("Development", false)]
    [InlineData("automatedtesting", false)]
    [InlineData("AutomatedTesting", true)]
    public void AutomatedTestingEndpointIsMappedOnlyInExactEnvironment(
        string environmentName,
        bool expectedMapping)
    {
        var builder = WebApplication.CreateBuilder(
            new WebApplicationOptions
            {
                EnvironmentName = environmentName,
            });
        builder.Configuration["AutomatedTesting:SignInToken"] = "unit-test-token";
        using var app = builder.Build();

        app.MapAutomatedTestingEndpoints();

        IEndpointRouteBuilder routeBuilder = app;
        var routePatterns = routeBuilder.DataSources
            .SelectMany(static dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(static endpoint => endpoint.RoutePattern.RawText);

        routePatterns.Contains(
            AutomatedTestingEndpointRouteBuilderExtensions.SignInPath,
            StringComparer.Ordinal).ShouldBe(expectedMapping);
    }

}
