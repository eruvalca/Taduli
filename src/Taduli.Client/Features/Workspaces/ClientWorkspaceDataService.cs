using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Taduli.SharedKernel.Workspaces;

namespace Taduli.Client.Features.Workspaces;

internal sealed class ClientWorkspaceDataService(HttpClient httpClient)
    : IWorkspaceDataService
{
    public Task<WorkspaceSnapshot?> GetWorkspaceAsync(
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(async () =>
        {
            using var response = await httpClient.GetAsync(
                GetRelativeUri(WorkspaceDataApi.WorkspacePath),
                cancellationToken);
            if (response.StatusCode is HttpStatusCode.Unauthorized)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();
            return await ReadAsync<WorkspaceSnapshot>(
                response,
                cancellationToken);
        });

    public Task<WorkspaceList> CreateListAsync(
        CreateWorkspaceListRequest request,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(async () =>
        {
            using var response = await httpClient.PostAsJsonAsync(
                WorkspaceDataApi.ListsPath,
                request,
                cancellationToken);
            response.EnsureSuccessStatusCode();
            return await ReadAsync<WorkspaceList>(response, cancellationToken);
        });

    public Task<WorkspaceList> UpdateListAsync(
        Guid listId,
        UpdateWorkspaceListRequest request,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(async () =>
        {
            using var response = await httpClient.PutAsJsonAsync(
                GetListPath(listId),
                request,
                cancellationToken);
            response.EnsureSuccessStatusCode();
            return await ReadAsync<WorkspaceList>(response, cancellationToken);
        });

    public Task DeleteListAsync(
        Guid listId,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(async () =>
        {
            using var response = await httpClient.DeleteAsync(
                GetRelativeUri(GetListPath(listId)),
                cancellationToken);
            response.EnsureSuccessStatusCode();
        });

    public Task<WorkspaceTask> CreateTaskAsync(
        CreateWorkspaceTaskRequest request,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(async () =>
        {
            using var response = await httpClient.PostAsJsonAsync(
                WorkspaceDataApi.TasksPath,
                request,
                cancellationToken);
            response.EnsureSuccessStatusCode();
            return await ReadAsync<WorkspaceTask>(response, cancellationToken);
        });

    public Task<WorkspaceTask> UpdateTaskAsync(
        Guid taskId,
        UpdateWorkspaceTaskRequest request,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(async () =>
        {
            using var response = await httpClient.PutAsJsonAsync(
                GetTaskPath(taskId),
                request,
                cancellationToken);
            response.EnsureSuccessStatusCode();
            return await ReadAsync<WorkspaceTask>(response, cancellationToken);
        });

    public Task DeleteTaskAsync(
        Guid taskId,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(async () =>
        {
            using var response = await httpClient.DeleteAsync(
                GetRelativeUri(GetTaskPath(taskId)),
                cancellationToken);
            response.EnsureSuccessStatusCode();
        });

    public Task<WorkspaceTask> RestoreTaskAsync(
        Guid taskId,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(async () =>
        {
            using var response = await httpClient.PostAsync(
                GetRelativeUri($"{GetTaskPath(taskId)}/restore"),
                content: null,
                cancellationToken);
            response.EnsureSuccessStatusCode();
            return await ReadAsync<WorkspaceTask>(response, cancellationToken);
        });

    public Task SetTaskInMyDayAsync(
        Guid taskId,
        bool isInMyDay,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(async () =>
        {
            var path = $"{GetTaskPath(taskId)}/my-day";
            using var response = isInMyDay
                ? await httpClient.PostAsync(
                    GetRelativeUri(path),
                    content: null,
                    cancellationToken)
                : await httpClient.DeleteAsync(
                    GetRelativeUri(path),
                    cancellationToken);
            response.EnsureSuccessStatusCode();
        });

    private static string GetListPath(Guid listId) =>
        $"{WorkspaceDataApi.ListsPath}/{listId:D}";

    private static string GetTaskPath(Guid taskId) =>
        $"{WorkspaceDataApi.TasksPath}/{taskId:D}";

    private static Uri GetRelativeUri(string path) =>
        new(path, UriKind.Relative);

    private static async Task<T> ReadAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken) =>
        await response.Content.ReadFromJsonAsync<T>(cancellationToken)
        ?? throw new JsonException($"The workspace endpoint returned no {typeof(T).Name} payload.");

    private static async Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
    {
        try
        {
            return await operation();
        }
        catch (HttpRequestException exception)
        {
            throw new WorkspacePersistenceException(
                "The workspace could not be saved.",
                exception);
        }
        catch (JsonException exception)
        {
            throw new WorkspacePersistenceException(
                "The workspace response could not be read.",
                exception);
        }
    }

    private static async Task ExecuteAsync(Func<Task> operation)
    {
        try
        {
            await operation();
        }
        catch (HttpRequestException exception)
        {
            throw new WorkspacePersistenceException(
                "The workspace could not be saved.",
                exception);
        }
    }
}
