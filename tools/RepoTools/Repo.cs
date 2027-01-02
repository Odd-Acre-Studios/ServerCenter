namespace RepoTools;

/// <summary>The repo this program is in.</summary>
public static class Repo
{
    /// <summary>The folder above this program that has global.json.</summary>
    public static string FindRoot()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "global.json")))
            folder = folder.Parent;
        return folder?.FullName ?? throw new Problem("the repo wasn't found above " + AppContext.BaseDirectory);
    }
}
