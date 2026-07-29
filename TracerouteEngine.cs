using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace VisualTraceroute;

public sealed class TracerouteEngine
{
    private const int BufferSize = 32;
    private static readonly TimeSpan HostnameLookupTimeout = TimeSpan.FromMilliseconds(1500);

    public int MaxHops { get; set; } = 30;
    public int TimeoutMs { get; set; } = 3000;
    public int ProbesPerHop { get; set; } = 3;

    public async Task RunAsync(string target, IProgress<HopResult> progress, CancellationToken cancellationToken)
    {
        IPAddress destination = await ResolveTargetAsync(target, cancellationToken).ConfigureAwait(false);

        byte[] buffer = new byte[BufferSize];
        Random.Shared.NextBytes(buffer);

        using var ping = new Ping();
        var timeout = TimeSpan.FromMilliseconds(TimeoutMs);

        for (int ttl = 1; ttl <= MaxHops; ttl++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var hop = new HopResult { HopNumber = ttl };
            var options = new PingOptions(ttl, true);
            bool reachedDestination = false;
            IPAddress? replyAddress = null;

            for (int probe = 0; probe < ProbesPerHop; probe++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    PingReply reply = await ping.SendPingAsync(destination, timeout, buffer, options, cancellationToken)
                        .ConfigureAwait(false);

                    switch (reply.Status)
                    {
                        case IPStatus.TtlExpired:
                        case IPStatus.Success:
                            replyAddress ??= reply.Address;
                            hop.RoundTripsMs.Add(reply.RoundtripTime);
                            if (reply.Status == IPStatus.Success)
                            {
                                reachedDestination = true;
                            }
                            break;

                        case IPStatus.TimedOut:
                            hop.RoundTripsMs.Add(null);
                            break;

                        default:
                            hop.RoundTripsMs.Add(null);
                            replyAddress ??= reply.Address;
                            break;
                    }
                }
                catch (PingException)
                {
                    hop.RoundTripsMs.Add(null);
                }
            }

            hop.Address = replyAddress;
            if (replyAddress != null)
            {
                hop.Hostname = await TryResolveHostnameAsync(replyAddress, cancellationToken).ConfigureAwait(false);
            }

            if (replyAddress == null)
            {
                hop.Status = HopStatus.TimedOut;
            }
            else if (reachedDestination || replyAddress.Equals(destination))
            {
                hop.Status = HopStatus.Success;
                hop.IsDestination = true;
            }
            else
            {
                hop.Status = HopStatus.Success;
            }

            progress.Report(hop);

            if (hop.IsDestination)
            {
                break;
            }
        }
    }

    private static async Task<IPAddress> ResolveTargetAsync(string target, CancellationToken cancellationToken)
    {
        if (IPAddress.TryParse(target, out var direct))
        {
            return direct;
        }

        try
        {
            var addresses = await Dns.GetHostAddressesAsync(target, cancellationToken).ConfigureAwait(false);
            return addresses.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork)
                ?? addresses.FirstOrDefault()
                ?? throw new InvalidOperationException($"'{target}' の名前解決に失敗しました。");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"ホスト名 '{target}' を解決できませんでした: {ex.Message}", ex);
        }
    }

    private static async Task<string?> TryResolveHostnameAsync(IPAddress address, CancellationToken cancellationToken)
    {
        try
        {
            var entry = await Dns.GetHostEntryAsync(address)
                .WaitAsync(HostnameLookupTimeout, cancellationToken)
                .ConfigureAwait(false);
            return entry.HostName;
        }
        catch
        {
            return null;
        }
    }
}
