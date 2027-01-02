namespace RepoTools.Tests;

/// <summary>An empty folder that is deleted again.</summary>
public sealed class TemporaryRepo : IDisposable
{
    public string Folder { get; } = Directory.CreateTempSubdirectory("repo-tools-").FullName;

    public void Dispose() => Directory.Delete(Folder, recursive: true);
}
