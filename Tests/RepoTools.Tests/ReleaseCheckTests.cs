namespace RepoTools.Tests;

/// <summary>Whether a release still has to be made. GitHub's answers are made up.</summary>
public sealed class ReleaseCheckTests
{
    private const string Tag = "agent-v1.2.3";
    private static readonly Answer RepoIsThere = new(0, "someone/app\n", "");

    [Fact]
    public void AReleaseThatIsThereIsSkipped() => Exists(RepoIsThere, new Answer(0, Tag + "\n", "")).Should().BeTrue();

    [Fact]
    public void AReleaseGitHubDoesNotKnowIsMade() => Exists(RepoIsThere, new Answer(1, "", "gh: Not Found (HTTP 404)\n")).Should().BeFalse();

    [Theory]
    [InlineData("error connecting to api.github.com")]
    [InlineData("gh: Bad credentials (HTTP 401)")]
    [InlineData("gh: API rate limit exceeded (HTTP 403)")]
    [InlineData("gh: Server Error (HTTP 502)")]
    [InlineData("")]
    public void AnyOtherFailureStops(string error) =>
        FluentActions.Invoking(() => Exists(RepoIsThere, new Answer(1, "", error))).Should().Throw<Problem>().WithMessage($"*{error}*");

    [Fact]
    public void ARepoThatCannotBeSeenStops() =>
        FluentActions.Invoking(() => Exists(new Answer(1, "", "gh: Not Found (HTTP 404)"), new Answer(1, "", "gh: Not Found (HTTP 404)")))
            .Should().Throw<Problem>();

    [Fact]
    public void AnAnswerAboutAnotherReleaseStops() =>
        FluentActions.Invoking(() => Exists(RepoIsThere, new Answer(0, "agent-v9.9.9\n", ""))).Should().Throw<Problem>();

    [Theory]
    [InlineData]
    [InlineData("")]
    [InlineData("--bogus")]
    [InlineData("one", "two")]
    public void AnythingButOneTagStops(params string[] options) =>
        FluentActions.Invoking(() => ReleaseCheck.Run(".", options, TextWriter.Null)).Should().Throw<Problem>();

    private static bool Exists(Answer repo, Answer release) =>
        ReleaseCheck.Exists("someone/app", Tag, arguments => arguments[1].Contains("/releases/") ? release : repo);
}
