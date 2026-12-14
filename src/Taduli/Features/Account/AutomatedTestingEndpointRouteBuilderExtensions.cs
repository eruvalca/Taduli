using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Taduli.Data;

namespace Taduli.Features.Account;

internal static class AutomatedTestingEndpointRouteBuilderExtensions
{
    internal const string EnvironmentName = "AutomatedTesting";
    internal const string SignInPath = "/__testing/sign-in";
    internal const string TokenHeaderName = "X-Taduli-Automated-Testing-Token";

    private const string TokenConfigurationKey = "AutomatedTesting:SignInToken";

    public static IEndpointConventionBuilder? MapAutomatedTestingEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var environment = endpoints.ServiceProvider.GetRequiredService<IHostEnvironment>();
        if (!string.Equals(
            environment.EnvironmentName,
            EnvironmentName,
            StringComparison.Ordinal))
        {
            return null;
        }

        var expectedToken = endpoints.ServiceProvider
            .GetRequiredService<IConfiguration>()[TokenConfigurationKey];

        if (string.IsNullOrWhiteSpace(expectedToken))
        {
            throw new InvalidOperationException(
                $"The '{TokenConfigurationKey}' configuration value is required in {EnvironmentName}.");
        }

        return endpoints.MapPost(
            SignInPath,
            async Task<IResult> (
                HttpContext httpContext,
                [FromQuery] string? email,
                [FromQuery] string? displayName,
                CancellationToken cancellationToken) =>
            {
                var statusCodePagesFeature =
                    httpContext.Features.Get<IStatusCodePagesFeature>();
                statusCodePagesFeature?.Enabled = false;

                var suppliedToken = httpContext.Request.Headers[TokenHeaderName].ToString();
                if (string.IsNullOrEmpty(suppliedToken)
                    || !TokensMatch(expectedToken, suppliedToken))
                {
                    return Results.Unauthorized();
                }

                if (string.IsNullOrWhiteSpace(email))
                {
                    return Results.BadRequest("An email address is required.");
                }

                var signInManager = httpContext.RequestServices
                    .GetRequiredService<SignInManager<ApplicationUser>>();
                var provisioningService = httpContext.RequestServices
                    .GetRequiredService<IAccountProvisioningService>();
                var provisioningResult = await provisioningService.ProvisionAsync(
                    email,
                    displayName,
                    externalLogin: null,
                    cancellationToken);

                switch (provisioningResult)
                {
                    case AccountProvisioningFailed failed:
                        return Results.UnprocessableEntity(failed.ErrorMessage);
                    case AccountProvisioningSucceeded succeeded:
                        await signInManager.SignInAsync(
                            succeeded.User,
                            isPersistent: false,
                            EnvironmentName);
                        return Results.NoContent();
                    case null:
                        throw new UnreachableException(
                            "Account provisioning returned an empty union.");
                }
            })
            .AllowAnonymous()
            .DisableAntiforgery();
    }

    private static bool TokensMatch(string expected, string supplied)
    {
        var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(expected));
        var suppliedHash = SHA256.HashData(Encoding.UTF8.GetBytes(supplied));
        return CryptographicOperations.FixedTimeEquals(expectedHash, suppliedHash);
    }

}
