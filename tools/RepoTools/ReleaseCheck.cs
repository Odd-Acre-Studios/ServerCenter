namespace RepoTools;

/// <summary>Decides whether a release still has to be made.</summary>
public static class ReleaseCheck
{
    private const string Usage = "./Scripts/release-check.sh <tag>";

    public static int Run(string root, string[] options, TextWriter output)
    {
        if (options is not [{ Length: > 0 } tag] || tag.StartsWith('-'))
            throw new Problem("say which release to look for. Usage: " + Usage);
        string repo = Environment.GetEnvironmentVariable("GITHUB_REPOSITORY") is { Length: > 0 } named
            ? named
            : Programs.Need("gh", root, "repo", "view", "--json", "nameWithOwner", "--jq", ".nameWithOwner").Trim();

        string line = "SKIP=" + (Exists(repo, tag, arguments => Programs.Ask("gh", root, arguments)) ? "true" : "false");
        output.WriteLine($"{tag}: {line}");
        if (Environment.GetEnvironmentVariable("GITHUB_OUTPUT") is { Length: > 0 } file)
            File.AppendAllText(file, line + "\n");
        return 0;
    }

    /// <summary>Whether the release is on GitHub. Anything but a clear yes or no is a problem.</summary>
    /// <param name="gh">Runs gh with these words.</param>
    public static bool Exists(string repo, string tag, Func<string[], Answer> gh)
    {
        // GitHub says "not found" for a repo it won't show as well, so first see that it does show this one.
        Answer seen = gh(["api", $"repos/{repo}", "--jq", ".full_name"]);
        if (!seen.Worked)
            throw new Problem($"GitHub doesn't show {repo}, so whether {tag} exists isn't known: {seen.Errors.Trim()}");

        Answer release = gh(["api", $"repos/{repo}/releases/tags/{tag}", "--jq", ".tag_name"]);
        if (release.Worked && release.Output.Trim() == tag)
            return true;
        if (!release.Worked && release.Errors.Contains("(HTTP 404)"))
            return false;
        throw new Problem($"GitHub gave no clear answer about {tag}: {(release.Errors + release.Output).Trim()}");
    }
}
