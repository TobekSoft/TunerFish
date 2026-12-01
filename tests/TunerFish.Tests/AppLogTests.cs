using TunerFish.Services;

namespace TunerFish.Tests;

/// <summary>
/// Mirrors the Android app's AppLogTest case for case, as far as the desktop shares it: the shared text
/// and the stored areas are the phone's (it keeps the log in a table); here Serilog writes the files.
/// </summary>
public sealed class AppLogTests
{
    [Fact]
    public void TheToken_NeverGetsIn_FromAStreamUrl_AHeader_OrJson()
    {
        Assert.Equal("Source error: http://192.168.1.33:8096/Audio/abc/stream?static=true&api_key=…",
                     AppLog.Redact("Source error: http://192.168.1.33:8096/Audio/abc/stream?static=true&api_key=0123456789abcdef"));
        Assert.Equal("…?api_key=…&tag=x", AppLog.Redact("…?api_key=secret&tag=x"));
        Assert.Equal("MediaBrowser Client=\"TunerFish\", Token=\"…\"", AppLog.Redact("MediaBrowser Client=\"TunerFish\", Token=\"secret\""));
        Assert.Equal("""{"AccessToken":"…","User":{}}""", AppLog.Redact("""{"AccessToken": "secret","User":{}}"""));
        Assert.Equal("""{"Username":"me","Pw":"…"}""", AppLog.Redact("""{"Username":"me","Pw":"hunter2"}"""));
    }

    [Fact]
    public void OrdinaryText_IsLeftAlone()
    {
        const string text = "Can't reach http://100.64.0.5:8096: timeout";
        Assert.Equal(text, AppLog.Redact(text));
    }

    [Fact]
    public void LongMessages_AreCut()
    {
        Assert.Equal(AppLog.MaxMessage, AppLog.Clean(new string('x', AppLog.MaxMessage + 500)).Length);
    }

    [Fact]
    public void ACrash_KeepsTheErrorAndWhereItHappened_WithoutSecrets()
    {
        Exception error;
        try { throw new InvalidOperationException("bad url ?api_key=secret"); }
        catch (Exception e) { error = e; }

        var text = AppLog.Crash(error);

        Assert.StartsWith("System.InvalidOperationException: bad url ?api_key=…", text);
        Assert.Contains("AppLogTests", text); // the stack trace
        Assert.DoesNotContain("secret", text);
    }

    // ---------------------------------------------------------------- anonymised, for Report a problem

    [Fact]
    public void Anonymise_NumbersTheAddresses_ByFirstAppearance_LinkOrNot()
    {
        const string log = """
            2026-11-08 15:00:43  Server    Using http://192.168.0.20:8096
            2026-11-08 15:01:02  Server    Couldn't reach https://music.example.com: No route to host (music.example.com:443)
            2026-11-08 15:01:03  Server    No address answers (http://192.168.0.250:8096)
            2026-11-08 15:01:04  Server    No server found on this network (192.168.0.57/24)
            2026-11-08 15:01:05  Server    Using http://192.168.0.20:8096
            """;
        Assert.Equal("""
            2026-11-08 15:00:43  Server    Using http://<address 1>:8096
            2026-11-08 15:01:02  Server    Couldn't reach https://<address 2>: No route to host (<address 2>:443)
            2026-11-08 15:01:03  Server    No address answers (http://<address 3>:8096)
            2026-11-08 15:01:04  Server    No server found on this network (<address 4>/24)
            2026-11-08 15:01:05  Server    Using http://<address 1>:8096
            """, AppLog.Anonymise(log, null, null));
    }

    [Fact]
    public void Anonymise_NeverMistakesOneAddressForThePartOfAnother()
    {
        Assert.Equal("http://<address 1>:8096 then http://<address 2>:8096",
                     AppLog.Anonymise("http://192.168.0.20:8096 then http://192.168.0.2:8096", null, null));
        Assert.Equal("http://<address 1>:8096 and http://<address 2>",
                     AppLog.Anonymise("http://[fd00::5]:8096 and http://nas", null, null));
    }

    [Fact]
    public void Anonymise_TheUserNameAndHomeFolder()
    {
        Assert.Equal("Signed in as <user> at http://<address 1>:8096 · Couldn't read ~/.config/TunerFish/settings.json",
                     AppLog.Anonymise("Signed in as sam at http://192.168.0.20:8096 · Couldn't read /home/sam/.config/TunerFish/settings.json",
                                      "sam", "/home/sam"));
        Assert.Equal("<user> played Samba classics", AppLog.Anonymise("sam played Samba classics", "sam", null)); // whole names only
    }

    [Fact]
    public void Anonymise_LeavesTitlesTimesAndVersionsAlone()
    {
        const string text = "2026-11-08 15:00:36  App       Started TunerFish 0.9.11 on Linux Mint 22.3, .NET 10.0.14 · Couldn't play Breathe: 404";
        Assert.Equal(text, AppLog.Anonymise(text, "me", "/home/me"));
    }

    [Fact]
    public void Newest_TheLastLines_OldestFirst() =>
        Assert.Equal("c\nd", AppLog.Newest(["a", "b", "c", "d"], 2));
}
