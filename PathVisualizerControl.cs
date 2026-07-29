using System.Drawing.Drawing2D;

namespace VisualTraceroute;

public sealed class PathVisualizerControl : Panel
{
    private const int NodeDiameter = 44;
    private const int NodeSpacing = 130;
    private const int TopMargin = 40;
    private const int LabelHeight = 60;

    private readonly List<HopResult> _hops = new();

    public PathVisualizerControl()
    {
        DoubleBuffered = true;
        AutoScroll = true;
        BackColor = Color.White;
        Height = TopMargin + NodeDiameter + LabelHeight + 20;
    }

    public void Clear()
    {
        _hops.Clear();
        AutoScrollMinSize = Size.Empty;
        Invalidate();
    }

    public void SetOrUpdateHop(HopResult hop)
    {
        int index = _hops.FindIndex(h => h.HopNumber == hop.HopNumber);
        if (index >= 0)
        {
            _hops[index] = hop;
        }
        else
        {
            _hops.Add(hop);
            _hops.Sort((a, b) => a.HopNumber.CompareTo(b.HopNumber));
        }

        AutoScrollMinSize = new Size(_hops.Count * NodeSpacing + 60, 0);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        if (_hops.Count == 0)
        {
            using var emptyBrush = new SolidBrush(Color.Gray);
            using var emptyFont = new Font(Font.FontFamily, 10f);
            g.DrawString("トレース結果はまだありません。ホストを入力して開始してください。", emptyFont, emptyBrush, 20, 20);
            return;
        }

        int scrollX = AutoScrollPosition.X;
        int centerY = TopMargin + NodeDiameter / 2;

        using var linePen = new Pen(Color.FromArgb(180, 180, 180), 3f);
        using var nodeFont = new Font(Font.FontFamily, 11f, FontStyle.Bold);
        using var labelFont = new Font(Font.FontFamily, 8.5f);
        using var rttFont = new Font(Font.FontFamily, 8.5f, FontStyle.Bold);

        for (int i = 0; i < _hops.Count; i++)
        {
            int cx = scrollX + 30 + i * NodeSpacing + NodeDiameter / 2;

            if (i > 0)
            {
                int prevCx = scrollX + 30 + (i - 1) * NodeSpacing + NodeDiameter / 2;
                g.DrawLine(linePen, prevCx + NodeDiameter / 2, centerY, cx - NodeDiameter / 2, centerY);
            }

            var hop = _hops[i];
            Color nodeColor = GetColorForHop(hop);

            var nodeRect = new Rectangle(cx - NodeDiameter / 2, centerY - NodeDiameter / 2, NodeDiameter, NodeDiameter);
            using var nodeBrush = new SolidBrush(nodeColor);
            using var nodeBorder = new Pen(Color.FromArgb(90, 90, 90), 1.5f);
            g.FillEllipse(nodeBrush, nodeRect);
            g.DrawEllipse(nodeBorder, nodeRect);

            string hopNumText = hop.HopNumber.ToString();
            var numSize = g.MeasureString(hopNumText, nodeFont);
            g.DrawString(hopNumText, nodeFont, Brushes.White, cx - numSize.Width / 2, centerY - numSize.Height / 2);

            string rttText = hop.Status == HopStatus.TimedOut
                ? "timeout"
                : hop.AverageRtt is { } avg ? $"{avg:F0} ms" : "-";
            var rttSize = g.MeasureString(rttText, rttFont);
            g.DrawString(rttText, rttFont, new SolidBrush(nodeColor), cx - rttSize.Width / 2, centerY + NodeDiameter / 2 + 4);

            string addrText = hop.DisplayAddress;
            var addrSize = g.MeasureString(addrText, labelFont);
            g.DrawString(addrText, labelFont, Brushes.Black, cx - addrSize.Width / 2, centerY + NodeDiameter / 2 + 22);

            string hostText = TruncateForDisplay(hop.Hostname);
            if (!string.IsNullOrEmpty(hostText))
            {
                var hostSize = g.MeasureString(hostText, labelFont);
                g.DrawString(hostText, labelFont, Brushes.Gray, cx - hostSize.Width / 2, centerY + NodeDiameter / 2 + 36);
            }

            if (hop.IsDestination)
            {
                using var destPen = new Pen(Color.FromArgb(40, 40, 40), 2f);
                var outerRect = Rectangle.Inflate(nodeRect, 5, 5);
                g.DrawEllipse(destPen, outerRect);
            }
        }
    }

    private static string TruncateForDisplay(string? hostname)
    {
        if (string.IsNullOrEmpty(hostname))
        {
            return string.Empty;
        }

        return hostname.Length > 18 ? hostname[..16] + "…" : hostname;
    }

    private static Color GetColorForHop(HopResult hop)
    {
        if (hop.Status == HopStatus.TimedOut || hop.Address is null)
        {
            return Color.FromArgb(160, 160, 160);
        }

        double? rtt = hop.AverageRtt;
        if (rtt is null)
        {
            return Color.FromArgb(160, 160, 160);
        }

        return rtt switch
        {
            <= 30 => Color.FromArgb(46, 160, 67),
            <= 80 => Color.FromArgb(154, 197, 45),
            <= 150 => Color.FromArgb(240, 173, 30),
            <= 300 => Color.FromArgb(235, 110, 40),
            _ => Color.FromArgb(214, 50, 50),
        };
    }
}
