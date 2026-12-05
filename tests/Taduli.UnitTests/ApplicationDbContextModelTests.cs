using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Taduli.Data;
using Taduli.Data.Entities;

namespace Taduli.UnitTests;

public sealed class ApplicationDbContextModelTests
{
    [Fact]
    public void DataModelSeparatesSharedListsFromPersonalState()
    {
        using var context = CreateContext();
        var taskItem = context.Model.FindEntityType(typeof(TaskItem)).ShouldNotBeNull();
        var taskListMember = context.Model.FindEntityType(typeof(TaskListMember)).ShouldNotBeNull();
        var taskUserState = context.Model.FindEntityType(typeof(TaskUserState)).ShouldNotBeNull();
        var myDayEntry = context.Model.FindEntityType(typeof(MyDayEntry)).ShouldNotBeNull();

        taskItem.FindProperty("WorkspaceId").ShouldBeNull();
        taskItem.GetForeignKeys()
            .ShouldContain(static foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(TaskList));
        taskListMember.FindPrimaryKey()?.Properties
            .Select(static property => property.Name)
            .ShouldBe([nameof(TaskListMember.TaskListId), nameof(TaskListMember.UserId)]);
        taskUserState.FindPrimaryKey()?.Properties
            .Select(static property => property.Name)
            .ShouldBe([nameof(TaskUserState.TaskItemId), nameof(TaskUserState.UserId)]);
        myDayEntry.FindPrimaryKey()?.Properties
            .Select(static property => property.Name)
            .ShouldBe(
                [
                    nameof(MyDayEntry.TaskItemId),
                    nameof(MyDayEntry.UserId),
                    nameof(MyDayEntry.LocalDate),
                ]);
    }

    [Fact]
    public void DataModelUsesGeneratedGuidKeysAndDatabaseConcurrencyTokens()
    {
        using var context = CreateContext();
        var entityTypes = new[]
        {
            typeof(Workspace),
            typeof(TaskList),
            typeof(TaskItem),
            typeof(TaskStep),
        };

        foreach (var entityType in entityTypes)
        {
            var idProperty = context.Model
                .FindEntityType(entityType)
                .ShouldNotBeNull()
                .FindPrimaryKey()
                .ShouldNotBeNull()
                .Properties.ShouldHaveSingleItem();

            idProperty.ClrType.ShouldBe(typeof(Guid));
            idProperty.ValueGenerated.ShouldBe(ValueGenerated.OnAdd);
        }

        context.Model.FindEntityType(typeof(TaskList))
            .ShouldNotBeNull()
            .FindProperty(nameof(TaskList.RowVersion))
            .ShouldNotBeNull()
            .IsConcurrencyToken.ShouldBeTrue();
        context.Model.FindEntityType(typeof(TaskItem))
            .ShouldNotBeNull()
            .FindProperty(nameof(TaskItem.RowVersion))
            .ShouldNotBeNull()
            .IsConcurrencyToken.ShouldBeTrue();
    }

    [Fact]
    public void DataModelEnforcesDefaultListIdempotencyAndSoftDeleteQueries()
    {
        using var context = CreateContext();
        var taskList = context.Model.FindEntityType(typeof(TaskList)).ShouldNotBeNull();
        var defaultListIndex = taskList.GetIndexes()
            .Where(static index =>
                index.Properties.Select(static property => property.Name).SequenceEqual(
                    new[] { nameof(TaskList.WorkspaceId) },
                    StringComparer.Ordinal))
            .ShouldHaveSingleItem();

        defaultListIndex.IsUnique.ShouldBeTrue();
        defaultListIndex.GetFilter().ShouldBe("[IsDefault] = CAST(1 AS bit)");

        context.Model.FindEntityType(typeof(TaskItem))
            .ShouldNotBeNull()
            .GetIndexes()
            .ShouldContain(static index =>
                index.IsUnique
                && index.Properties.Select(static property => property.Name).SequenceEqual(
                    new[] { nameof(TaskItem.CreatedByUserId), nameof(TaskItem.ClientOperationId) },
                    StringComparer.Ordinal));

        AssertHasOneQueryFilter(context, typeof(TaskItem));
        AssertHasOneQueryFilter(context, typeof(TaskStep));
        AssertHasOneQueryFilter(context, typeof(TaskUserState));
        AssertHasOneQueryFilter(context, typeof(MyDayEntry));
    }

    private static void AssertHasOneQueryFilter(ApplicationDbContext context, Type entityType)
    {
        var filters = context.Model
            .FindEntityType(entityType)
            .ShouldNotBeNull()
            .GetDeclaredQueryFilters();

        filters.ShouldHaveSingleItem().Expression.ShouldNotBeNull();
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=TaduliModelTests;Trusted_Connection=True")
            .Options;

        return new ApplicationDbContext(options);
    }
}
