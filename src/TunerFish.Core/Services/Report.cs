using TunerFish.Resources;
using TunerFish.ViewModels;

namespace TunerFish.Services;

/// <summary>
/// About → Report a problem / Suggest a feature: a GitHub issue or an email, filled in with a few short
/// questions and what the app runs on. The user writes and sends it; the app never sends anything. The
/// log isn't in the link (GitHub's are short, and mail apps differ): the user copies the anonymised log
/// (<see cref="AppLog.Anonymise"/>) and pastes it in.
/// </summary>
public static class Report
{
    /// <summary>Where emailed reports go (forwarded on tobeksoft.com), as on Android.</summary>
    public const string Email = "tunerfish@tobeksoft.com";
    public const string NewIssue = "https://github.com/TobekSoft/TunerFish/issues/new";

    /// <summary>"TunerFish 0.9.11 (Desktop): problem", the issue's title and the email's subject.</summary>
    public static string Subject(bool problem, string appName, string version) =>
        Words.Format(problem ? Strings.Report_Subject_Problem : Strings.Report_Subject_Suggestion, appName, version);

    private static IEnumerable<string> Questions(bool problem, string appName) => problem
        ? [Strings.Report_Question_Doing, Strings.Report_Question_Happened, Strings.Report_Question_Expected]
        : [Words.Format(Strings.Report_Question_Suggestion, appName)];

    /// <summary>A new GitHub issue with the questions as headings, a place for the log, and <paramref name="system"/> at the end.</summary>
    public static Uri GitHubIssue(bool problem, string appName, string version, string system)
    {
        var body = string.Concat(Questions(problem, appName).Select(q => $"### {q}\n\n\n\n"));
        if (problem) body += $"### {Strings.Report_Heading_Log}\n\n```\n{Strings.Report_Hint_PasteLog}\n```\n\n";
        body += $"---\n{system}\n";
        return new Uri($"{NewIssue}?title={Uri.EscapeDataString(Subject(problem, appName, version))}&body={Uri.EscapeDataString(body)}");
    }

    /// <summary>An email to <see cref="Email"/>: the questions with room under each, a place for the log, then <paramref name="system"/>.</summary>
    public static Uri MailTo(bool problem, string appName, string version, string system)
    {
        var body = string.Concat(Questions(problem, appName).Select(q => $"{q}\r\n\r\n\r\n\r\n"));
        if (problem) body += $"{Strings.Report_Heading_Log}: {Strings.Report_Hint_PasteLog}\r\n\r\n\r\n\r\n";
        body += $"—\r\n{system}\r\n";
        return new Uri($"mailto:{Email}?subject={Uri.EscapeDataString(Subject(problem, appName, version))}&body={Uri.EscapeDataString(body)}");
    }
}
