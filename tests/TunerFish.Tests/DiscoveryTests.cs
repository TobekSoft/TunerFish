using System.Net;
using System.Net.Sockets;
using System.Text;
using TunerFish.Services;
using TunerFish.Tests.Support;

namespace TunerFish.Tests;

/// <summary>Finding a Jellyfin server on the home network for the sign-in screen. Mirrors the Android app's DiscoveryTest.</summary>
public sealed class DiscoveryTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // ---------------------------------------------------------------- replies

    [Fact]
    public void ParseReply_ReadsJellyfinsDiscoveryAnswer() => Assert.Equal(
        new FoundServer("http://192.168.0.20:8096", "38b1fb1d", "den", FoundBy.Broadcast),
        Discovery.ParseReply("""{"Address":"http://192.168.0.20:8096/","Id":"38b1fb1d","Name":"den","EndpointAddress":null}"""));

    [Fact]
    public void ParseReply_IgnoresAnythingElse()
    {
        Assert.Null(Discovery.ParseReply("who is JellyfinServer?"));
        Assert.Null(Discovery.ParseReply("""{"Address":"http://x:8096","Name":"no id"}"""));
        Assert.Null(Discovery.ParseReply("""{"Id":"1","Name":"no address"}"""));
    }

    [Fact]
    public void ParseInfo_TakesOnlyAJellyfinServer()
    {
        Assert.Equal(
            new FoundServer("http://192.168.0.20:8096", "38b1", "den", FoundBy.Probe),
            Discovery.ParseInfo("http://192.168.0.20:8096",
                """{"LocalAddress":"http://192.168.0.20:8096","ServerName":"den","ProductName":"Jellyfin Server","Id":"38b1"}"""));
        Assert.Null(Discovery.ParseInfo("http://x:8096", """{"ServerName":"emby","ProductName":"Emby Server","Id":"1"}"""));
        Assert.Null(Discovery.ParseInfo("http://x:8096", "<html>router</html>"));
    }

    [Fact]
    public void Merge_SameServerFoundTwiceIsListedOnce_FirstKept() => Assert.Equal(
        [new FoundServer("http://a:8096", "1", "den", FoundBy.Broadcast), new FoundServer("http://c:8096", "2", "other", FoundBy.Broadcast)],
        Discovery.Merge([
            new FoundServer("http://a:8096", "1", "den", FoundBy.Broadcast),
            new FoundServer("http://b:8096", "1", "den", FoundBy.Broadcast),
            new FoundServer("http://c:8096", "2", "other", FoundBy.Broadcast),
        ]));

    // ---------------------------------------------------------------- addresses

    [Fact]
    public void ProbeAddresses_EveryOtherHostOnTheNetwork()
    {
        var list = Discovery.ProbeAddresses("192.168.0.57", 24);
        Assert.Equal(253, list.Count);
        Assert.Equal("http://192.168.0.1:8096", list[0]);
        Assert.Equal("http://192.168.0.254:8096", list[^1]);
        Assert.DoesNotContain("http://192.168.0.57:8096", list);
    }

    [Fact]
    public void ProbeAddresses_ABigNetworkIsCutToTheSlash24AroundThisComputer()
    {
        var list = Discovery.ProbeAddresses("10.1.2.3", 16);
        Assert.Equal(253, list.Count);
        Assert.All(list, a => Assert.StartsWith("http://10.1.2.", a));
    }

    [Fact]
    public void ProbeAddresses_TinyNetworks()
    {
        Assert.Equal(["http://192.168.0.2:8096"], Discovery.ProbeAddresses("192.168.0.1", 30));
        Assert.Empty(Discovery.ProbeAddresses("192.168.0.1", 31));
        Assert.Empty(Discovery.ProbeAddresses("not an address", 24));
    }

    [Fact]
    public void BroadcastAddress_OfTheNetwork()
    {
        Assert.Equal("192.168.0.255", Discovery.BroadcastAddress("192.168.0.57", 24));
        Assert.Equal("10.1.255.255", Discovery.BroadcastAddress("10.1.2.3", 16));
        Assert.Null(Discovery.BroadcastAddress("192.168.0.1", 32));
    }

    // ---------------------------------------------------------------- on the network

    /// <summary>A fake Jellyfin answering discovery on a local UDP port; returns the socket (its port) to dispose.</summary>
    private static UdpClient DiscoveryResponder(string reply)
    {
        var udp = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        _ = Task.Run(async () =>
        {
            try
            {
                var r = await udp.ReceiveAsync();
                if (Encoding.UTF8.GetString(r.Buffer) == Discovery.Message)
                    await udp.SendAsync(Encoding.UTF8.GetBytes(reply), r.RemoteEndPoint);
            }
            catch (Exception) { } // disposed at the end of the test
        });
        return udp;
    }

    private static int PortOf(UdpClient udp) => ((IPEndPoint)udp.Client.LocalEndPoint!).Port;

    [Fact]
    public async Task ByBroadcast_CollectsTheReplies()
    {
        using var responder = DiscoveryResponder("""{"Address":"http://192.168.0.20:8096","Id":"srv1","Name":"den"}""");
        var found = await new Discovery().ByBroadcastAsync([IPAddress.Loopback], PortOf(responder), TimeSpan.FromSeconds(1));
        Assert.Equal([new FoundServer("http://192.168.0.20:8096", "srv1", "den", FoundBy.Broadcast)], found);
    }

    [Fact]
    public async Task ByBroadcast_NothingAnswers()
    {
        using var silent = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        Assert.Empty(await new Discovery().ByBroadcastAsync([IPAddress.Loopback], PortOf(silent), TimeSpan.FromMilliseconds(300)));
    }

    /// <summary>A router at http://router answering with a web page; everything else goes over the network.</summary>
    private sealed class WithRouter() : DelegatingHandler(new HttpClientHandler())
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            request.RequestUri!.Host == "router"
                ? Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("<html>router</html>") })
                : base.SendAsync(request, ct);
    }

    [Fact]
    public async Task ByProbe_FindsTheJellyfinServersOnly()
    {
        using var jellyfin = new FakeJellyfinServer();
        using var http = new HttpClient(new WithRouter()) { Timeout = TimeSpan.FromSeconds(2) };

        var found = await new Discovery(http).ByProbeAsync([FakeJellyfinServer.DeadUrl(), "http://router", jellyfin.Url]);

        Assert.Equal([new FoundServer(jellyfin.Url, FakeJellyfinServer.ServerId, "Fake", FoundBy.Probe)], found);
    }
}
