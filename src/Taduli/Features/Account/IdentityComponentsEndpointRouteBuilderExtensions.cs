using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.MicrosoftAccount;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;
using Taduli.Data;
using Taduli.Features.Account.Pages;

namespace Microsoft.AspNetCore.Routing;

internal static partial class IdentityComponentsEndpointRouteBuilderExtensions
{
    // These endpoints are required by the Identity Razor components defined in the /Components/Account/Pages directory of this project.
    extension(IEndpointRouteBuilder endpoints)
    {
        public IEndpointConventionBuilder MapAdditionalIdentityEndpoints()
        {
            ArgumentNullException.ThrowIfNull(endpoints);

            var accountGroup = endpoints.MapGroup("/Account");

            accountGroup.MapPost("/PerformExternalLogin", static async (
                HttpContext context,
                [FromServices] SignInManager<ApplicationUser> signInManager,
                [FromForm] string returnUrl) =>
            {
                await context.SignOutAsync(IdentityConstants.ExternalScheme);

                IEnumerable<KeyValuePair<string, StringValues>> query = [
                    new("ReturnUrl", returnUrl),
                    new("Action", ExternalLogin.LoginCallbackAction)];

                var redirectUrl = UriHelper.BuildRelative(
                    context.Request.PathBase,
                    "/Account/ExternalLogin",
                    QueryString.Create(query));

                var properties = signInManager.ConfigureExternalAuthenticationProperties(
                    MicrosoftAccountDefaults.AuthenticationScheme,
                    redirectUrl);
                properties.Items["ReturnUrl"] = returnUrl;
                return TypedResults.Challenge(properties, [MicrosoftAccountDefaults.AuthenticationScheme]);
            });

            accountGroup.MapPost("/Logout", static async (
                HttpContext context,
                [FromServices] SignInManager<ApplicationUser> signInManager,
                [FromForm] string? returnUrl) =>
            {
                await signInManager.SignOutAsync();

                returnUrl = string.IsNullOrWhiteSpace(returnUrl)
                    ? "/"
                    : returnUrl;

                IEnumerable<KeyValuePair<string, StringValues>> query = [
                    new("state", "signed-out"),
                    new("ReturnUrl", returnUrl),
                ];

                var loginUrl = UriHelper.BuildRelative(
                    context.Request.PathBase,
                    "/Account/Login",
                    QueryString.Create(query));

                return TypedResults.LocalRedirect(loginUrl);
            });

            var manageGroup = accountGroup.MapGroup("/Manage").RequireAuthorization();

            var loggerFactory = endpoints.ServiceProvider.GetRequiredService<ILoggerFactory>();
            var downloadLogger = loggerFactory.CreateLogger("DownloadPersonalData");

            manageGroup.MapPost("/DownloadPersonalData", [RequireAntiforgeryToken] async (
                HttpContext context,
                [FromServices] UserManager<ApplicationUser> userManager) =>
            {
                var antiforgeryValidationFeature = context.Features.Get<IAntiforgeryValidationFeature>();
                if (antiforgeryValidationFeature is not { IsValid: true })
                {
                    return Results.BadRequest(antiforgeryValidationFeature?.Error?.Message ?? "Antiforgery validation failed.");
                }

                var user = await userManager.GetUserAsync(context.User);
                if (user is null)
                {
                    return Results.NotFound($"Unable to load user with ID '{userManager.GetUserId(context.User)}'.");
                }

                var userId = await userManager.GetUserIdAsync(user);
                LogPersonalDataDownload(downloadLogger, userId);

                // Only include personal data for download
                var personalData = new Dictionary<string, string>(StringComparer.Ordinal);
                var personalDataProps = typeof(ApplicationUser).GetProperties().Where(
                    static prop => Attribute.IsDefined(prop, typeof(PersonalDataAttribute)));
                foreach (var p in personalDataProps)
                {
                    personalData.Add(p.Name, Convert.ToString(p.GetValue(user), CultureInfo.InvariantCulture) ?? "null");
                }

                var logins = await userManager.GetLoginsAsync(user);
                foreach (var l in logins)
                {
                    personalData.Add($"{l.LoginProvider} external login provider key", l.ProviderKey);
                }

                var fileBytes = JsonSerializer.SerializeToUtf8Bytes(personalData);

                context.Response.Headers.TryAdd("Content-Disposition", "attachment; filename=PersonalData.json");
                return TypedResults.File(fileBytes, contentType: "application/json", fileDownloadName: "PersonalData.json");
            });

            return accountGroup;
        }
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "User with ID '{UserId}' asked for their personal data.")]
    private static partial void LogPersonalDataDownload(ILogger logger, string userId);
}
