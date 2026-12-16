using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Taduli.SharedKernel.Workspaces;

namespace Taduli.Client.Features.Workspaces;

internal sealed class ClientWorkspaceDataService(HttpClient httpClient)
    : IWorkspaceDataService
{
    public async Task<WorkspaceSnapshot?> GetWorkspaceAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync(
            GetRelativeUri(WorkspaceDataApi.WorkspacePath),
            cancellationToken);
        if (response.StatusCode is HttpStatusCode.Unauthorized)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await ReadAsync<WorkspaceSnapshot>(response, cancellationToken);
    }

    public async Task<WorkspaceTask> CreateTaskAsync(
        CreateWorkspaceTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(
            WorkspaceDataApi.TasksPath,
            request,
            cancellationToken);
        response.EnsureSuccessStatusCode();
        return await ReadAsync<WorkspaceTask>(response, cancellationToken);
    }

    public async Task<WorkspaceTask> UpdateTaskAsync(
        Guid taskId,
        UpdateWorkspaceTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PutAsJsonAsync(
            GetTaskPath(taskId),
            request,
            cancellationToken);
        response.EnsureSuccessStatusCode();
        return await ReadAsync<WorkspaceTask>(response, cancellationToken);
    }

    public async Task DeleteTaskAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.DeleteAsync(
            GetRelativeUri(GetTaskPath(taskId)),
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task SetTaskInMyDayAsync(
        Guid taskId,
        bool isInMyDay,
        CancellationToken cancellationToken = default)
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
    }

    private static string GetTaskPath(Guid taskId) =>
        $"{WorkspaceDataApi.TasksPath}/{taskId:D}";

    private static Uri GetRelativeUri(string path) =>
        new(path, UriKind.Relative);

    private static async Task<T> ReadAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken) =>
        await response.Content.ReadFromJsonAsync<T>(cancellationToken)
        ?? throw new JsonException($"The workspace endpoint returned no {typeof(T).Name} payload.");
}
