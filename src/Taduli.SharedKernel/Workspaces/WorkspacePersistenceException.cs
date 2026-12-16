namespace Taduli.SharedKernel.Workspaces;

public sealed class WorkspacePersistenceException : Exception
{
    public WorkspacePersistenceException()
    {
    }

    public WorkspacePersistenceException(string message)
        : base(message)
    {
    }

    public WorkspacePersistenceException(
        string message,
        Exception innerException)
        : base(message, innerException)
    {
    }
}
