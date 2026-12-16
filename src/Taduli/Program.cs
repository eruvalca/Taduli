using System.Globalization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.FluentUI.AspNetCore.Components;
using Taduli.Components;
using Taduli.Data;
using Taduli.Features.Account;
using Taduli.Features.DemoData;
using Taduli.Features.Workspaces;
using Taduli.SharedKernel.DemoData;
using Taduli.SharedKernel.Workspaces;
using Taduli.UI.Features.Lists;

var builder = WebApplication.CreateBuilder(args);
var isAutomatedTesting = string.Equals(
    builder.Environment.EnvironmentName,
    AutomatedTestingEndpointRouteBuilderExtensions.EnvironmentName,
    StringComparison.Ordinal);
if (isAutomatedTesting)
{
    var automatedTestingHttpPort = builder.Configuration.GetValue<int?>(
        "AutomatedTesting:HttpPort");
    if (automatedTestingHttpPort is int httpPort)
    {
        builder.WebHost.UseUrls(
            $"http://localhost:{httpPort.ToString(CultureInfo.InvariantCulture)}");
    }

    builder.WebHost.UseStaticWebAssets();
}

builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents()
    .AddAuthenticationStateSerialization();
builder.Services.AddFluentUIComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IDemoDataService, ServerDemoDataService>();
builder.Services.AddScoped<IWorkspaceDataService, ServerWorkspaceDataService>();
builder.Services.AddScoped<WorkspaceRepository>();
builder.Services.AddScoped<ListCatalog>();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();
builder.Services.AddScoped<IAccountProvisioningService, AccountProvisioningService>();
builder.Services.AddSingleton(TimeProvider.System);

var authenticationBuilder = builder.Services.AddAuthentication(static options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    });

authenticationBuilder.AddIdentityCookies();
if (!isAutomatedTesting)
{
    authenticationBuilder.AddMicrosoftAccount(options =>
        {
            options.ClientId = builder.Configuration["Authentication:Microsoft:ClientId"]
                ?? throw new InvalidOperationException("Microsoft authentication client ID is not configured.");
            options.ClientSecret = builder.Configuration["Authentication:Microsoft:ClientSecret"]
                ?? throw new InvalidOperationException("Microsoft authentication client secret is not configured.");
            options.AuthorizationEndpoint = "https://login.microsoftonline.com/consumers/oauth2/v2.0/authorize";
            options.TokenEndpoint = "https://login.microsoftonline.com/consumers/oauth2/v2.0/token";
            options.Events.OnRemoteFailure = static context =>
            {
                var failure = context.Failure;
                var remoteError = failure?.Data["error"] as string;
                var errorDescription = failure?.Data["error_description"] as string
                    ?? failure?.Message
                    ?? string.Empty;
                var isUnsupportedAccount =
                    string.Equals(
                        remoteError,
                        "account_type_not_supported",
                        StringComparison.OrdinalIgnoreCase)
                    || errorDescription.Contains("AADSTS50020", StringComparison.OrdinalIgnoreCase)
                    || errorDescription.Contains(
                        "account type is not supported",
                        StringComparison.OrdinalIgnoreCase);
                var state = string.Equals(
                    remoteError,
                    "access_denied",
                    StringComparison.OrdinalIgnoreCase)
                        ? "canceled"
                        : isUnsupportedAccount
                                ? "unsupported"
                                : "failed";
                context.HandleResponse();

                var returnUrl = context.Properties?.Items.TryGetValue(
                    "ReturnUrl",
                    out var storedReturnUrl) is true
                        ? storedReturnUrl
                        : null;
                var query = new Dictionary<string, string?>(StringComparer.Ordinal)
                {
                    ["state"] = state,
                    ["ReturnUrl"] = returnUrl,
                };
                var loginPath = context.Request.PathBase.Add("/Account/Login");
                context.Response.Redirect($"{loginPath}{QueryString.Create(query)}");
                return Task.CompletedTask;
            };
        });
}

var connectionString = builder.Configuration.GetConnectionString("tadulidb")
    ?? throw new InvalidOperationException("Connection string 'tadulidb' not found.");

builder.Services.AddPooledDbContextFactory<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.EnrichSqlServerDbContext<ApplicationDbContext>();

builder.Services.AddScoped(static serviceProvider =>
    serviceProvider.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext());

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(static options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddClaimsPrincipalFactory<ApplicationUserClaimsPrincipalFactory>()
    .AddDefaultTokenProviders();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(
        typeof(Taduli.Client._Imports).Assembly,
        typeof(Taduli.UI._Imports).Assembly);

// Add additional endpoints required by the Identity /Account Razor components.
app.MapAdditionalIdentityEndpoints();
if (isAutomatedTesting)
{
    app.MapAutomatedTestingEndpoints();
}
app.MapDemoDataEndpoints();
app.MapWorkspaceEndpoints();

app.MapDefaultEndpoints();

await app.RunAsync(CancellationToken.None);
