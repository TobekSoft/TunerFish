using System.Text.RegularExpressions;

namespace TunerFish.Services;

/// <summary>What part of the app a log entry is about. Written as its name (a word).</summary>
public enum LogArea { App, Server, Playback, Plays, Marks, Crash }

/// <summary>
/// The app's log: what helps with a bug report (connections, errors, crashes), kept in files for the
/// user to read and pass on by hand. Never a secret in it. The desktop writes it (Serilog, daily files);
/// this is the part both apps share, a port of the Android app's <c>AppLog.kt</c> (tests in <c>AppLogTests</c>).
/// </summary>
public static partial class AppLog
{
    /// <summary>The longest message kept (a crash's stack trace is cut there).</summary>
    public const int MaxMessage = 8000;

    [GeneratedRegex("""(api_key=)[^&\s"']+""", RegexOptions.IgnoreCase)]
    private static partial Regex ApiKey();

    [GeneratedRegex("""(Token=")[^"]*(")""")]
    private static partial Regex Token();

    [GeneratedRegex(@"""(AccessToken)""\s*:\s*""[^""]*""")]
    private static partial Regex AccessToken();

    [GeneratedRegex(@"""(Pw)""\s*:\s*""[^""]*""")]
    private static partial Regex Password();

    /// <summary><paramref name="text"/> without the session token or a password, wherever they turn up (stream URLs, headers, JSON).</summary>
    public static string Redact(string text)
    {
        text = ApiKey().Replace(text, "$1…");
        text = Token().Replace(text, "$1…$2");
        text = AccessToken().Replace(text, "\"$1\":\"…\"");
        return Password().Replace(text, "\"$1\":\"…\"");
    }

    /// <summary>A message as it's written: no secrets, and not too long.</summary>
    public static string Clean(string message)
    {
        var text = Redact(message);
        return text.Length <= MaxMessage ? text : text[..MaxMessage];
    }

    /// <summary>A crash: the error and where it happened.</summary>
    public static string Crash(Exception error) => Clean(error.ToString());

    // Hosts in links ("http://192.168.1.20:8096", "https://music.example.com"), bracketed IPv6 too.
    [GeneratedRegex(@"\b[a-z][a-z0-9+.\-]*://(\[[^\]\s]+\]|[^/\s:?#'""()<>\[\]]+)", RegexOptions.IgnoreCase)]
    private static partial Regex LinkHost();

    // A bare IPv4 address ("No route to host (192.168.0.x:8096)", "this network (192.168.0.x/24)").
    [GeneratedRegex(@"(?<![\w.])\d{1,3}(?:\.\d{1,3}){3}(?![\w]|\.\d)")]
    private static partial Regex IPv4();

    /// <summary>
    /// The log made fit to post in public (Report a problem): every server address becomes
    /// "&lt;address 1&gt;", "&lt;address 2&gt;"… (numbered by first appearance, so which one answered still
    /// shows, also where an address turns up without its link), the user name "&lt;user&gt;", and the home
    /// folder "~". Titles and everything else stay: they're often the clue.
    /// </summary>
    public static string Anonymise(string log, string? userName, string? homeFolder)
    {
        if (!string.IsNullOrEmpty(homeFolder) && homeFolder.Length > 1)
            log = log.Replace(homeFolder.TrimEnd('/'), "~", StringComparison.Ordinal);

        var hosts = new List<string>();
        void Note(string h) { if (!hosts.Contains(h, StringComparer.OrdinalIgnoreCase)) hosts.Add(h); }
        // Found in the order they appear, links and bare addresses alike.
        var found = LinkHost().Matches(log).Select(m => (m.Groups[1].Index, Host: m.Groups[1].Value))
            .Concat(IPv4().Matches(log).Select(m => (m.Index, Host: m.Value)))
            .OrderBy(f => f.Index);
        foreach (var f in found) Note(f.Host);
        if (hosts.Count > 0)
        {
            // Longest first, so 192.168.1.2 never eats the start of 192.168.1.20; whole names only.
            var pattern = string.Join("|", hosts.OrderByDescending(h => h.Length).Select(Regex.Escape));
            log = Regex.Replace(log, $@"(?<![\w.\-])(?:{pattern})(?![\w\-]|\.\w)",
                m => $"<address {hosts.FindIndex(h => string.Equals(h, m.Value, StringComparison.OrdinalIgnoreCase)) + 1}>",
                RegexOptions.IgnoreCase);
        }

        if (!string.IsNullOrWhiteSpace(userName))
            log = Regex.Replace(log, $@"(?<!\w){Regex.Escape(userName.Trim())}(?!\w)", "<user>");
        return log;
    }

    /// <summary>The last <paramref name="count"/> lines of the log, oldest first.</summary>
    public static string Newest(IEnumerable<string> lines, int count = 1000) =>
        string.Join("\n", lines.TakeLast(count));
}
