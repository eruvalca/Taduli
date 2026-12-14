using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Taduli.Data;
using Taduli.Data.Entities;

namespace Taduli.Features.Account;

internal sealed class AccountProvisioningService(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    ILookupNormalizer lookupNormalizer,
    TimeProvider timeProvider)
    : IAccountProvisioningService
{
    private const int MaxDisplayNameLength = 200;

    public Task<AccountProvisioningResult> ProvisionAsync(
        string email,
        string? displayName,
        ExternalLoginInfo? externalLogin,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        email = email.Trim();
        var normalizedDisplayName = NormalizeDisplayName(displayName);

        var executionStrategy = dbContext.Database.CreateExecutionStrategy();
        return executionStrategy.ExecuteAsync<AccountProvisioningResult>(
            async executionCancellationToken =>
            {
                await using var transaction = await dbContext.Database
                    .BeginTransactionAsync(executionCancellationToken);
                await AcquireAccountLockAsync(email, executionCancellationToken);
                var user = await userManager.FindByEmailAsync(email);

                if (user is not null && externalLogin is not null)
                {
                    var linkedUser = await userManager.FindByLoginAsync(
                        externalLogin.LoginProvider,
                        externalLogin.ProviderKey);

                    if (linkedUser is null)
                    {
                        return new AccountProvisioningFailed(
                            "This email is already associated with another account. Sign in with its original provider.");
                    }

                    if (!string.Equals(
                        linkedUser.Id,
                        user.Id,
                        StringComparison.Ordinal))
                    {
                        return new AccountProvisioningFailed(
                            "Microsoft authentication is already associated with another account.");
                    }
                }

                if (user is null)
                {
                    user = new ApplicationUser
                    {
                        UserName = email,
                        Email = email,
                        EmailConfirmed = true,
                        DisplayName = normalizedDisplayName
                            ?? NormalizeDisplayName(email)
                            ?? "Account",
                    };

                    var createResult = await userManager.CreateAsync(user);
                    if (!createResult.Succeeded)
                    {
                        return new AccountProvisioningFailed(
                            $"Error creating the account: {JoinErrors(createResult)}");
                    }
                }
                else if (normalizedDisplayName is not null
                    && !string.Equals(
                        user.DisplayName,
                        normalizedDisplayName,
                        StringComparison.Ordinal))
                {
                    var updateFailure = await UpdateDisplayNameAsync(
                        user,
                        normalizedDisplayName);
                    if (updateFailure is not null)
                    {
                        return updateFailure;
                    }
                }

                if (externalLogin is not null
                    && await userManager.FindByLoginAsync(
                        externalLogin.LoginProvider,
                        externalLogin.ProviderKey) is null)
                {
                    var addLoginResult = await userManager.AddLoginAsync(user, externalLogin);
                    if (!addLoginResult.Succeeded)
                    {
                        return new AccountProvisioningFailed(
                            "Microsoft authentication could not be linked to the new account.");
                    }
                }

                await EnsurePersonalAccountGraphAsync(user, executionCancellationToken);
                await transaction.CommitAsync(executionCancellationToken);

                return new AccountProvisioningSucceeded(user);
            },
            cancellationToken);
    }

    private async Task AcquireAccountLockAsync(
        string email,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = lookupNormalizer.NormalizeEmail(email)
            ?? throw new InvalidOperationException(
                "The Identity lookup normalizer returned no normalized email.");
        var lockResource = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(normalizedEmail)));
        var lockResourceParameter = new SqlParameter("@lockResource", lockResource);

        const string AcquireLockSql =
            "DECLARE @lockResult int; "
            + "EXEC @lockResult = sys.sp_getapplock "
            + "@Resource = @lockResource, "
            + "@LockMode = 'Exclusive', "
            + "@LockOwner = 'Transaction', "
            + "@LockTimeout = 30000; "
            + "IF @lockResult < 0 "
            + "THROW 50001, 'The account provisioning lock could not be acquired.', 1;";
        await dbContext.Database.ExecuteSqlRawAsync(
            AcquireLockSql,
            [lockResourceParameter],
            cancellationToken);
    }

    public Task<AccountProvisioningResult> EnsureProvisionedAsync(
        ApplicationUser user,
        string? displayName,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        var normalizedDisplayName = NormalizeDisplayName(displayName);

        var executionStrategy = dbContext.Database.CreateExecutionStrategy();
        return executionStrategy.ExecuteAsync<AccountProvisioningResult>(
            async executionCancellationToken =>
            {
                await using var transaction = await dbContext.Database
                    .BeginTransactionAsync(executionCancellationToken);
                await AcquireAccountLockAsync(
                    user.Email
                        ?? throw new InvalidOperationException(
                            "The account being provisioned has no email address."),
                    executionCancellationToken);
                await dbContext.Entry(user).ReloadAsync(executionCancellationToken);
                if (normalizedDisplayName is not null
                    && !string.Equals(
                        user.DisplayName,
                        normalizedDisplayName,
                        StringComparison.Ordinal))
                {
                    var updateFailure = await UpdateDisplayNameAsync(
                        user,
                        normalizedDisplayName);
                    if (updateFailure is not null)
                    {
                        return updateFailure;
                    }
                }

                await EnsurePersonalAccountGraphAsync(user, executionCancellationToken);
                await transaction.CommitAsync(executionCancellationToken);

                return new AccountProvisioningSucceeded(user);
            },
            cancellationToken);
    }

    private static string JoinErrors(IdentityResult result) =>
        string.Join(
            ", ",
            result.Errors.Select(static error => error.Description));

    private async Task<AccountProvisioningFailed?> UpdateDisplayNameAsync(
        ApplicationUser user,
        string displayName)
    {
        user.DisplayName = displayName;
        var updateResult = await userManager.UpdateAsync(user);
        return updateResult.Succeeded
            ? null
            : new AccountProvisioningFailed(
                $"Error updating the account: {JoinErrors(updateResult)}");
    }

    private static string? NormalizeDisplayName(string? displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return null;
        }

        var trimmedDisplayName = displayName.Trim();
        return trimmedDisplayName.Length <= MaxDisplayNameLength
            ? trimmedDisplayName
            : trimmedDisplayName[..MaxDisplayNameLength];
    }

    private async Task EnsurePersonalAccountGraphAsync(
        ApplicationUser user,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var workspace = await dbContext.Workspaces
            .SingleOrDefaultAsync(
                workspace => workspace.OwnerUserId == user.Id,
                cancellationToken);

        if (workspace is null)
        {
            workspace = new Workspace
            {
                OwnerUserId = user.Id,
                TimeZoneId = TimeZoneInfo.Utc.Id,
                CreatedAtUtc = now,
            };
            dbContext.Workspaces.Add(workspace);
        }

        var defaultList = workspace.Id == Guid.Empty
            ? null
            : await dbContext.TaskLists
                .SingleOrDefaultAsync(
                    list => list.WorkspaceId == workspace.Id && list.IsDefault,
                    cancellationToken);

        if (defaultList is null)
        {
            defaultList = workspace.Id == Guid.Empty
                ? null
                : await dbContext.TaskLists.SingleOrDefaultAsync(
                    list => list.WorkspaceId == workspace.Id
                        && list.Name == "Tasks",
                    cancellationToken);

            if (defaultList is null)
            {
                defaultList = new TaskList
                {
                    Name = "Tasks",
                    IsDefault = true,
                    CreatedByUserId = user.Id,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now,
                    Workspace = workspace,
                };
                dbContext.TaskLists.Add(defaultList);
            }
            else
            {
                defaultList.IsDefault = true;
                defaultList.UpdatedAtUtc = now;
            }
        }

        var membership = defaultList.Id == Guid.Empty
            ? null
            : await dbContext.TaskListMembers.SingleOrDefaultAsync(
                member => member.TaskListId == defaultList.Id && member.UserId == user.Id,
                cancellationToken);

        if (membership is null)
        {
            membership = new TaskListMember
            {
                UserId = user.Id,
                Role = TaskListRole.Owner,
                Position = 0,
                AddedAtUtc = now,
                TaskList = defaultList,
            };
            dbContext.TaskListMembers.Add(membership);
        }
        else
        {
            membership.Role = TaskListRole.Owner;
            membership.Position = 0;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
