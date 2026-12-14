using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Taduli.Data;
using Taduli.Data.Entities;
using Taduli.Features.Account;
using Taduli.Testing;

namespace Taduli.IntegrationTests;

[Collection(AspireTestHostDefinition.Name)]
public sealed class AutomatedAuthenticationTests(AspireTestHostFixture fixture)
{
    [Fact]
    public async Task FirstAutomatedSignInProvisionsCompleteAccountGraph()
    {
        var email = CreateEmail();
        using var client = fixture.CreateHttpClient();
        using var request = CreateSignInRequest(fixture, email);
        using var response = await client.SendAsync(
            request,
            TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await using var dbContext = await CreateDbContextAsync();
        var user = await dbContext.Users.SingleAsync(
            candidate => candidate.Email == email,
            TestContext.Current.CancellationToken);
        var workspace = await dbContext.Workspaces.SingleAsync(
            candidate => candidate.OwnerUserId == user.Id,
            TestContext.Current.CancellationToken);
        var defaultList = await dbContext.TaskLists.SingleAsync(
            candidate => candidate.WorkspaceId == workspace.Id && candidate.IsDefault,
            TestContext.Current.CancellationToken);
        var membership = await dbContext.TaskListMembers.SingleAsync(
            candidate => candidate.TaskListId == defaultList.Id && candidate.UserId == user.Id,
            TestContext.Current.CancellationToken);

        user.Email.ShouldBe(email);
        user.UserName.ShouldBe(email);
        user.DisplayName.ShouldBe(email);
        user.EmailConfirmed.ShouldBeTrue();
        workspace.TimeZoneId.ShouldBe("UTC");
        workspace.OwnerUserId.ShouldBe(user.Id);
        defaultList.WorkspaceId.ShouldBe(workspace.Id);
        defaultList.Name.ShouldBe("Tasks");
        defaultList.CreatedByUserId.ShouldBe(user.Id);
        defaultList.IsDefault.ShouldBeTrue();
        membership.TaskListId.ShouldBe(defaultList.Id);
        membership.UserId.ShouldBe(user.Id);
        membership.Role.ShouldBe(TaskListRole.Owner);
        membership.Position.ShouldBe(0);
    }

    [Fact]
    public async Task RepeatedAutomatedSignInDoesNotDuplicateAccountGraph()
    {
        var email = CreateEmail();
        using var client = fixture.CreateHttpClient();

        using var firstRequest = CreateSignInRequest(fixture, email);
        using var firstResponse = await client.SendAsync(
            firstRequest,
            TestContext.Current.CancellationToken);
        firstResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await using var firstContext = await CreateDbContextAsync();
        var firstUser = await firstContext.Users.SingleAsync(
            candidate => candidate.Email == email,
            TestContext.Current.CancellationToken);
        var firstWorkspace = await firstContext.Workspaces.SingleAsync(
            candidate => candidate.OwnerUserId == firstUser.Id,
            TestContext.Current.CancellationToken);
        var firstList = await firstContext.TaskLists.SingleAsync(
            candidate => candidate.WorkspaceId == firstWorkspace.Id && candidate.IsDefault,
            TestContext.Current.CancellationToken);
        var firstMembership = await firstContext.TaskListMembers.SingleAsync(
            candidate => candidate.TaskListId == firstList.Id && candidate.UserId == firstUser.Id,
            TestContext.Current.CancellationToken);

        using var secondRequest = CreateSignInRequest(fixture, email);
        using var secondResponse = await client.SendAsync(
            secondRequest,
            TestContext.Current.CancellationToken);

        secondResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await using var dbContext = await CreateDbContextAsync();
        var user = await dbContext.Users.SingleAsync(
            candidate => candidate.Email == email,
            TestContext.Current.CancellationToken);
        var workspace = await dbContext.Workspaces.SingleAsync(
            candidate => candidate.OwnerUserId == user.Id,
            TestContext.Current.CancellationToken);

        (await dbContext.Users.CountAsync(
            candidate => candidate.Email == email,
            TestContext.Current.CancellationToken)).ShouldBe(1);
        (await dbContext.Workspaces.CountAsync(
            candidate => candidate.OwnerUserId == user.Id,
            TestContext.Current.CancellationToken)).ShouldBe(1);
        (await dbContext.TaskLists.CountAsync(
            candidate => candidate.WorkspaceId == workspace.Id,
            TestContext.Current.CancellationToken)).ShouldBe(1);
        (await dbContext.TaskListMembers.CountAsync(
            candidate => candidate.UserId == user.Id,
            TestContext.Current.CancellationToken)).ShouldBe(1);
        user.Id.ShouldBe(firstUser.Id);
        workspace.Id.ShouldBe(firstWorkspace.Id);
        var defaultList = await dbContext.TaskLists.SingleAsync(
            candidate => candidate.WorkspaceId == workspace.Id && candidate.IsDefault,
            TestContext.Current.CancellationToken);
        var membership = await dbContext.TaskListMembers.SingleAsync(
            candidate => candidate.TaskListId == defaultList.Id && candidate.UserId == user.Id,
            TestContext.Current.CancellationToken);
        defaultList.Id.ShouldBe(firstList.Id);
        membership.Role.ShouldBe(TaskListRole.Owner);
        membership.Position.ShouldBe(firstMembership.Position);
    }

    [Fact]
    public async Task ConcurrentAutomatedSignInsProvisionOnlyOneAccountGraph()
    {
        var email = CreateEmail();

        var signInTasks = new[]
        {
            SendSignInAsync(fixture, email),
            SendSignInAsync(fixture, email),
        };
        var statuses = await Task.WhenAll(signInTasks);

        statuses.ShouldAllBe(
            static status => status == HttpStatusCode.NoContent);

        await using var dbContext = await CreateDbContextAsync();
        var user = await dbContext.Users.SingleAsync(
            candidate => candidate.Email == email,
            TestContext.Current.CancellationToken);
        var workspace = await dbContext.Workspaces.SingleAsync(
            candidate => candidate.OwnerUserId == user.Id,
            TestContext.Current.CancellationToken);
        (await dbContext.Users.CountAsync(
            candidate => candidate.Email == email,
            TestContext.Current.CancellationToken)).ShouldBe(1);
        (await dbContext.Workspaces.CountAsync(
            candidate => candidate.OwnerUserId == user.Id,
            TestContext.Current.CancellationToken)).ShouldBe(1);
        (await dbContext.TaskLists.CountAsync(
            candidate => candidate.WorkspaceId == workspace.Id,
            TestContext.Current.CancellationToken)).ShouldBe(1);
        (await dbContext.TaskListMembers.CountAsync(
            candidate => candidate.UserId == user.Id,
            TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task ConcurrentReturningUserProvisioningReloadsLockedUserState()
    {
        var email = CreateEmail();
        var connectionString = await fixture.GetConnectionStringAsync(
            TestContext.Current.CancellationToken);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(
            options => options.UseSqlServer(connectionString));
        services.AddIdentityCore<ApplicationUser>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        services.AddScoped<IAccountProvisioningService, AccountProvisioningService>();
        services.AddSingleton(TimeProvider.System);
        await using var serviceProvider = services.BuildServiceProvider();

        await using var provisioningScope = serviceProvider.CreateAsyncScope();
        var provisioner = provisioningScope.ServiceProvider
            .GetRequiredService<IAccountProvisioningService>();
        var initialResult = await provisioner.ProvisionAsync(
            email,
            "Original Name",
            externalLogin: null,
            TestContext.Current.CancellationToken);
        ThrowIfProvisioningFailed(initialResult);

        await using var firstScope = serviceProvider.CreateAsyncScope();
        await using var secondScope = serviceProvider.CreateAsyncScope();
        var firstUser = await firstScope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>()
            .FindByEmailAsync(email);
        var secondUser = await secondScope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>()
            .FindByEmailAsync(email);
        firstUser.ShouldNotBeNull();
        secondUser.ShouldNotBeNull();

        var results = await Task.WhenAll(
            firstScope.ServiceProvider
                .GetRequiredService<IAccountProvisioningService>()
                .EnsureProvisionedAsync(
                    firstUser,
                    "Updated Name",
                    TestContext.Current.CancellationToken),
            secondScope.ServiceProvider
                .GetRequiredService<IAccountProvisioningService>()
                .EnsureProvisionedAsync(
                    secondUser,
                    "Updated Name",
                    TestContext.Current.CancellationToken));

        ThrowIfProvisioningFailed(results[0]);
        ThrowIfProvisioningFailed(results[1]);
        await using var dbContext = await CreateDbContextAsync();
        var updatedUser = await dbContext.Users.SingleAsync(
            candidate => candidate.Email == email,
            TestContext.Current.CancellationToken);
        updatedUser.DisplayName.ShouldBe("Updated Name");
    }

    [Fact]
    public async Task SignInEndpointRejectsMissingToken()
    {
        var email = CreateEmail();
        using var client = fixture.CreateHttpClient();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            CreateSignInUri(email));

        using var response = await client.SendAsync(
            request,
            TestContext.Current.CancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(
            HttpStatusCode.Unauthorized,
            customMessage: responseBody);
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        (await UserExistsAsync(email)).ShouldBeFalse();
    }

    [Fact]
    public async Task SignInEndpointRejectsWrongToken()
    {
        var email = CreateEmail();
        using var client = fixture.CreateHttpClient();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            CreateSignInUri(email));
        request.Headers.Add(
            AspireTestHostFixture.SignInTokenHeaderName,
            $"{fixture.SignInToken}-wrong");

        using var response = await client.SendAsync(
            request,
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        (await UserExistsAsync(email)).ShouldBeFalse();
    }

    [Fact]
    public async Task ValidTokenWithoutEmailIsRejected()
    {
        using var client = fixture.CreateHttpClient();
        await using var dbContext = await CreateDbContextAsync();
        var userCountBefore = await dbContext.Users.CountAsync(
            TestContext.Current.CancellationToken);
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            AspireTestHostFixture.SignInPath);
        request.Headers.Add(
            AspireTestHostFixture.SignInTokenHeaderName,
            fixture.SignInToken);

        using var response = await client.SendAsync(
            request,
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        (await dbContext.Users.CountAsync(
            TestContext.Current.CancellationToken)).ShouldBe(userCountBefore);
    }

    [Fact]
    public async Task UnauthenticatedAccessToProtectedPageIsRejectedOrRedirected()
    {
        using var client = fixture.CreateHttpClient(allowAutoRedirect: false);

        using var response = await client.GetAsync(
            new Uri("/auth", UriKind.Relative),
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location?.IsAbsoluteUri.ShouldBeTrue();
        response.Headers.Location?.PathAndQuery.ShouldStartWith(
            "/Account/Login?ReturnUrl=%2Fauth");
    }

    [Fact]
    public async Task IdentityApplicationCookieGrantsProtectedAccess()
    {
        var email = CreateEmail();
        using var client = fixture.CreateHttpClient();
        using var signInRequest = CreateSignInRequest(fixture, email);
        using var signInResponse = await client.SendAsync(
            signInRequest,
            TestContext.Current.CancellationToken);

        signInResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        signInResponse.Headers.GetValues("Set-Cookie")
            .ShouldContain(static cookie => cookie.StartsWith(
                ".AspNetCore.Identity.Application=",
                StringComparison.Ordinal));

        using var protectedResponse = await client.GetAsync(
            new Uri("/auth", UriKind.Relative),
            TestContext.Current.CancellationToken);
        var protectedHtml = await protectedResponse.Content.ReadAsStringAsync(
            TestContext.Current.CancellationToken);

        protectedResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        protectedResponse.RequestMessage?.RequestUri?.AbsolutePath.ShouldBe("/auth");
        protectedHtml.ShouldContain("You are authenticated");
        protectedHtml.ShouldContain(email);
    }

    private static string CreateEmail() =>
        $"automated-{Guid.NewGuid():N}@example.test";

    private static void ThrowIfProvisioningFailed(
        AccountProvisioningResult result)
    {
        switch (result)
        {
            case AccountProvisioningSucceeded:
                return;
            case AccountProvisioningFailed failed:
                throw new InvalidOperationException(failed.ErrorMessage);
            case null:
                throw new InvalidOperationException(
                    "Account provisioning returned an empty union.");
        }
    }

    private static string CreateSignInUri(string email) =>
        $"{AspireTestHostFixture.SignInPath}?email={Uri.EscapeDataString(email)}";

    private static HttpRequestMessage CreateSignInRequest(
        AspireTestHostFixture fixture,
        string email)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Post,
            CreateSignInUri(email));
        request.Headers.Add(
            AspireTestHostFixture.SignInTokenHeaderName,
            fixture.SignInToken);
        return request;
    }

    private static async Task<HttpStatusCode> SendSignInAsync(
        AspireTestHostFixture fixture,
        string email)
    {
        using var client = fixture.CreateHttpClient();
        using var request = CreateSignInRequest(fixture, email);
        using var response = await client.SendAsync(
            request,
            TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    private async Task<ApplicationDbContext> CreateDbContextAsync()
    {
        var connectionString = await fixture.GetConnectionStringAsync(
            TestContext.Current.CancellationToken);
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new ApplicationDbContext(options);
    }

    private async Task<bool> UserExistsAsync(string email)
    {
        await using var dbContext = await CreateDbContextAsync();
        return await dbContext.Users.AnyAsync(
            user => user.Email == email,
            TestContext.Current.CancellationToken);
    }
}
