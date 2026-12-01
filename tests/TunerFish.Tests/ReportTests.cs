using TunerFish.Services;

namespace TunerFish.Tests;

/// <summary>Report a problem / Suggest a feature: the GitHub issue and email links.</summary>
public sealed class ReportTests
{
    private const string System = "TunerFish 0.9.11 · Linux Mint 22.3 · mpv 0.37.0";

    private static Dictionary<string, string> Query(Uri uri) =>
        uri.Query.TrimStart('?').Split('&').Select(p => p.Split('=', 2))
           .ToDictionary(p => p[0], p => Uri.UnescapeDataString(p[1]));

    [Fact]
    public void AProblem_OnGitHub_HasTheQuestions_APlaceForTheLog_AndTheSystem()
    {
        var uri = Report.GitHubIssue(problem: true, "TunerFish", "0.9.11", System);
        var q = Query(uri);

        Assert.StartsWith("https://github.com/TobekSoft/TunerFish/issues/new?", uri.AbsoluteUri);
        Assert.Equal("TunerFish 0.9.11 (Desktop): problem", q["title"]);
        Assert.Equal("""
            ### What were you doing?



            ### What happened?



            ### What did you expect instead?



            ### App log

            ```
            Paste the log here (Report a problem → Copy log)
            ```

            ---
            TunerFish 0.9.11 · Linux Mint 22.3 · mpv 0.37.0

            """.ReplaceLineEndings("\n"), q["body"]);
    }

    [Fact]
    public void ASuggestion_ByEmail_AsksOneQuestion_AndHasNoLog()
    {
        var uri = Report.MailTo(problem: false, "TunerFish", "0.9.11", System);
        var q = Query(uri);

        Assert.StartsWith("mailto:tunerfish@tobeksoft.com?", uri.AbsoluteUri);
        Assert.Equal("TunerFish 0.9.11 (Desktop): suggestion", q["subject"]);
        Assert.Equal("What would you like TunerFish to do?\r\n\r\n\r\n\r\n—\r\n" + System + "\r\n", q["body"]);
        Assert.DoesNotContain("%0A", uri.AbsoluteUri.Replace("%0D%0A", "")); // line breaks are CRLF, as mailto: wants
    }

    [Fact]
    public void AProblem_ByEmail_SaysWhereTheLogGoes()
    {
        var uri = Report.MailTo(problem: true, "TunerFish", "0.9.11", System);
        var q = Query(uri);

        Assert.Equal("TunerFish 0.9.11 (Desktop): problem", q["subject"]);
        Assert.Equal(
            "What were you doing?\r\n\r\n\r\n\r\n" +
            "What happened?\r\n\r\n\r\n\r\n" +
            "What did you expect instead?\r\n\r\n\r\n\r\n" +
            "App log: Paste the log here (Report a problem → Copy log)\r\n\r\n\r\n\r\n" +
            "—\r\n" + System + "\r\n", q["body"]);
    }
}
