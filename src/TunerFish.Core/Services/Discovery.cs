using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using TunerFish.Models;

namespace TunerFish.Services;

/// <summary>How a server was found: Jellyfin's discovery broadcast, or asking port 8096 at each address.</summary>
public enum FoundBy { Broadcast, Probe }

/// <summary>A Jellyfin server found on the home network: where it answers, its id, its name, and by what.</summary>
public sealed record FoundServer(string Address, string Id, string Name, FoundBy By);

/// <summary>What a search of the home network found, and the network searched ("192.168.0.x/24", for the log).</summary>
public sealed record NetworkSearch(string Network, IReadOnlyList<FoundServer> Found);

/// <summary>
/// Finds Jellyfin servers on the home network for the sign-in screen. First Jellyfin's own discovery
/// (a UDP broadcast to port 7359, which servers with auto-discovery on answer, on any port); if nothing
/// answers, asking every address of the computer's network for /System/Info/Public on port 8096.
/// Port of the Android app's Discovery; the tests are mirrored.
/// </summary>
public sealed class Discovery
{
    /// <summary>Jellyfin's discovery port and message.</summary>
    public const int Port = 7359;
    public const string Message = "who is JellyfinServer?";
    private const int ProbesAtOnce = 128;

    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    private readonly HttpClient _http;

    public Discovery(HttpClient? http = null)
    {
        _http = http ?? new HttpClient(new SocketsHttpHandler { ConnectTimeout = TimeSpan.FromMilliseconds(800) })
        {
            Timeout = TimeSpan.FromMilliseconds(1500),
        };
    }

    /// <summary>
    /// Searches the network this computer is on (see <see cref="LocalNetwork"/>), or null if it isn't on one.
    /// Never throws; nothing found is an empty list.
    /// </summary>
    public async Task<NetworkSearch?> FindHereAsync()
    {
        if (LocalNetwork() is not var (ip, prefix)) return null;
        return new NetworkSearch($"{ip}/{prefix}", await FindAsync(ip, prefix).ConfigureAwait(false));
    }

    /// <summary>Broadcast first, then the probe if nothing answered. <paramref name="ip"/>/<paramref name="prefix"/>: this computer's IPv4 network.</summary>
    public async Task<IReadOnlyList<FoundServer>> FindAsync(string ip, int prefix)
    {
        var targets = new[] { "255.255.255.255", BroadcastAddress(ip, prefix) }
            .Where(t => t != null).Select(t => IPAddress.Parse(t!)).ToList();
        var heard = await ByBroadcastAsync(targets).ConfigureAwait(false);
        return heard.Count > 0 ? heard : await ByProbeAsync(ProbeAddresses(ip, prefix)).ConfigureAwait(false);
    }

    /// <summary>Sends Jellyfin's discovery message to each of the targets and collects the replies for <paramref name="wait"/>.</summary>
    public async Task<IReadOnlyList<FoundServer>> ByBroadcastAsync(IReadOnlyList<IPAddress> targets, int port = Port, TimeSpan? wait = null)
    {
        var found = new List<FoundServer>();
        try
        {
            using var udp = new UdpClient(AddressFamily.InterNetwork) { EnableBroadcast = true };
            var message = Encoding.UTF8.GetBytes(Message);
            foreach (var t in targets)
            {
                try { await udp.SendAsync(message, new IPEndPoint(t, port)).ConfigureAwait(false); }
                catch (SocketException) { } // a target this network can't send to; the others may do
            }
            using var cts = new CancellationTokenSource(wait ?? TimeSpan.FromMilliseconds(1500));
            while (true)
            {
                var r = await udp.ReceiveAsync(cts.Token).ConfigureAwait(false);
                if (ParseReply(Encoding.UTF8.GetString(r.Buffer)) is { } s) found.Add(s);
            }
        }
        catch (OperationCanceledException) { } // the wait is over
        catch (SocketException) { }            // no network to send on: nothing found
        return Merge(found);
    }

    /// <summary>Asks each address for /System/Info/Public, many at once; the Jellyfin servers among them, in the order given.</summary>
    public async Task<IReadOnlyList<FoundServer>> ByProbeAsync(IReadOnlyList<string> addresses)
    {
        using var gate = new SemaphoreSlim(ProbesAtOnce);
        var probes = addresses.Select(async a =>
        {
            await gate.WaitAsync().ConfigureAwait(false);
            try { return await ProbeAsync(a).ConfigureAwait(false); }
            finally { gate.Release(); }
        });
        var answers = await Task.WhenAll(probes).ConfigureAwait(false);
        return Merge(answers.OfType<FoundServer>().ToList());
    }

    private async Task<FoundServer?> ProbeAsync(string address)
    {
        try
        {
            using var resp = await _http.GetAsync(address + "/System/Info/Public").ConfigureAwait(false);
            return resp.IsSuccessStatusCode ? ParseInfo(address, await resp.Content.ReadAsStringAsync().ConfigureAwait(false)) : null;
        }
        catch (Exception)
        {
            return null; // refused, timed out, nothing there
        }
    }

    private sealed class Reply
    {
        public string? Address { get; set; }
        public string? Id { get; set; }
        public string? Name { get; set; }
    }

    /// <summary>A reply to the discovery broadcast, or null if it isn't one.</summary>
    public static FoundServer? ParseReply(string text)
    {
        Reply? r;
        try { r = JsonSerializer.Deserialize<Reply>(text, Json); }
        catch (JsonException) { return null; }
        if (string.IsNullOrWhiteSpace(r?.Address) || string.IsNullOrWhiteSpace(r.Id)) return null;
        return new FoundServer(r.Address.TrimEnd('/'), r.Id, string.IsNullOrWhiteSpace(r.Name) ? r.Address : r.Name, FoundBy.Broadcast);
    }

    /// <summary>/System/Info/Public from the address: a server if it says it's Jellyfin and has an id.</summary>
    public static FoundServer? ParseInfo(string address, string text)
    {
        PublicSystemInfo? info;
        try { info = JsonSerializer.Deserialize<PublicSystemInfo>(text, Json); }
        catch (JsonException) { return null; }
        if (string.IsNullOrWhiteSpace(info?.Id) || !info.ProductName.StartsWith("Jellyfin", StringComparison.OrdinalIgnoreCase)) return null;
        return new FoundServer(address.TrimEnd('/'), info.Id, string.IsNullOrWhiteSpace(info.ServerName) ? address : info.ServerName, FoundBy.Probe);
    }

    /// <summary>The same server found twice (both ways, or at two addresses) is listed once: the first.</summary>
    public static IReadOnlyList<FoundServer> Merge(IEnumerable<FoundServer> found) => found.DistinctBy(s => s.Id).ToList();

    /// <summary>For the log: how the servers were found.</summary>
    public static string LogText(FoundBy by) => by == FoundBy.Broadcast ? "Jellyfin's discovery" : "trying port 8096";

    /// <summary>
    /// The addresses to probe on port 8096: every host of the network <paramref name="ip"/>/<paramref name="prefix"/>,
    /// except this computer; a network bigger than a /24 is cut to the /24 around it (at most 253).
    /// </summary>
    public static IReadOnlyList<string> ProbeAddresses(string ip, int prefix)
    {
        if (IPv4(ip) is not { } own) return [];
        var bits = Math.Clamp(prefix, 24, 32);
        if (bits >= 31) return [];
        var mask = (0xFFFFFFFFu << (32 - bits));
        var network = own & mask;
        var last = network | ~mask;
        var list = new List<string>();
        for (var n = network + 1; n < last; n++)
            if (n != own) list.Add($"http://{Text(n)}:{JellyfinClient.DefaultPort}");
        return list;
    }

    /// <summary>The network's own broadcast address ("192.168.0.255"), or null for a /31 or /32.</summary>
    public static string? BroadcastAddress(string ip, int prefix)
    {
        if (IPv4(ip) is not { } own || prefix is < 0 or > 30) return null;
        var hostBits = prefix == 0 ? 0xFFFFFFFFu : (1u << (32 - prefix)) - 1;
        return Text(own | hostBits);
    }

    /// <summary>
    /// This computer's IPv4 address and prefix on its home network: the first Ethernet or Wi-Fi
    /// interface that's up and has a gateway. Interfaces without a gateway (VPNs such as NetBird or
    /// Tailscale, Docker's bridges) aren't the home network. Null if there's none.
    /// </summary>
    public static (string Ip, int Prefix)? LocalNetwork()
    {
        try
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up) continue;
                if (nic.NetworkInterfaceType is not (NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211
                    or NetworkInterfaceType.GigabitEthernet or NetworkInterfaceType.FastEthernetT)) continue;
                var props = nic.GetIPProperties();
                if (!props.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork
                                                     && !g.Address.Equals(IPAddress.Any))) continue;
                var v4 = props.UnicastAddresses.FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetwork);
                if (v4 != null) return (v4.Address.ToString(), v4.PrefixLength);
            }
        }
        catch (NetworkInformationException) { }
        return null;
    }

    private static uint? IPv4(string text)
    {
        var parts = text.Trim().Split('.');
        if (parts.Length != 4) return null;
        uint n = 0;
        foreach (var p in parts)
        {
            if (!byte.TryParse(p, out var b)) return null;
            n = (n << 8) | b;
        }
        return n;
    }

    private static string Text(uint n) => $"{n >> 24}.{(n >> 16) & 0xFF}.{(n >> 8) & 0xFF}.{n & 0xFF}";
}
