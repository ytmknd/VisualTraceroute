# Visual Traceroute

A Windows desktop app that visualizes network traceroute paths in real time. Each hop is drawn as a color-coded node on an animated graph, alongside a detailed grid of round-trip times, hostnames, and status per hop.

![Platform](https://img.shields.io/badge/platform-Windows-blue)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![License](https://img.shields.io/badge/license-MIT-green)

## Features

- **Live path visualization** — hops appear as connected nodes as soon as they respond, so you can watch the route to the destination build up in real time.
- **Color-coded latency** — each node's color reflects its average round-trip time (green for fast, red for slow, gray for timeouts), making bottlenecks easy to spot at a glance.
- **Detailed hop grid** — a sortable table lists hop number, IP address, resolved hostname, individual probe times, average RTT, and status for every hop.
- **Configurable probing** — adjust max hops, per-probe timeout, and number of probes per hop to fit your network conditions.
- **Cancelable traces** — stop an in-progress trace at any time.

## Requirements

- Windows 10/11
- [.NET 10.0 SDK](https://dotnet.microsoft.com/download) (or the corresponding runtime to run a published build)

## Getting Started

Clone the repository and run the app with the .NET SDK:

```powershell
git clone <repository-url>
cd VisualTraceroute
dotnet run
```

Or build a self-contained executable:

```powershell
dotnet publish -c Release -r win-x64
```

The published output will be under `bin/Release/net10.0-windows/win-x64/publish/`.

## Usage

1. Enter a target hostname or IP address (defaults to `8.8.8.8`).
2. Optionally adjust **Max Hops**, **Timeout**, and **Probes** per hop.
3. Click **Start** (or press Enter) to begin tracing. Hops appear live in both the graph and the grid below.
4. Click **Stop** at any time to cancel an in-progress trace.

## How It Works

Visual Traceroute sends ICMP echo requests with increasing TTL values (using .NET's `System.Net.NetworkInformation.Ping`), the same technique used by traditional `tracert`/`traceroute` tools. For each hop, it:

1. Sends one or more ICMP probes with a given TTL.
2. Records the responding router's IP address and round-trip time for each probe.
3. Attempts a reverse DNS lookup to resolve the hop's hostname.
4. Reports the result to the UI, which updates the graph and grid incrementally.

Tracing stops once the destination responds or the configured max hop count is reached.

## Project Structure

| File | Description |
|---|---|
| `Program.cs` | Application entry point. |
| `MainForm.cs` | Main window: input controls, hop grid, and status bar. |
| `TracerouteEngine.cs` | Core traceroute logic (ICMP probing, DNS resolution). |
| `PathVisualizerControl.cs` | Custom control that renders the animated hop graph. |
| `HopResult.cs` | Data model representing a single hop's results. |

## License

This project is licensed under the [MIT License](LICENSE).
