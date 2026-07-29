using System.Net;

namespace VisualTraceroute;

public enum HopStatus
{
    Pending,
    Success,
    TimedOut,
    Unreachable,
}

public sealed class HopResult
{
    public required int HopNumber { get; init; }
    public IPAddress? Address { get; set; }
    public string? Hostname { get; set; }
    public List<long?> RoundTripsMs { get; } = new();
    public HopStatus Status { get; set; } = HopStatus.Pending;
    public bool IsDestination { get; set; }

    public double? AverageRtt
    {
        get
        {
            var valid = RoundTripsMs.Where(r => r.HasValue).Select(r => r!.Value).ToList();
            return valid.Count > 0 ? valid.Average() : null;
        }
    }

    public string DisplayAddress => Address?.ToString() ?? "*";

    public string DisplayHostname => Hostname ?? "-";
}
