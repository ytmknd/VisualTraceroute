namespace VisualTraceroute;

public sealed class MainForm : Form
{
    private readonly TextBox _txtTarget;
    private readonly Button _btnStart;
    private readonly Button _btnStop;
    private readonly NumericUpDown _numMaxHops;
    private readonly NumericUpDown _numTimeout;
    private readonly NumericUpDown _numProbes;
    private readonly PathVisualizerControl _visualizer;
    private readonly DataGridView _dgvHops;
    private readonly ToolStripStatusLabel _statusLabel;
    private readonly ToolStripProgressBar _progressBar;

    private CancellationTokenSource? _cts;

    public MainForm()
    {
        Text = "Visual Traceroute";
        Width = 1100;
        Height = 720;
        MinimumSize = new Size(760, 480);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Yu Gothic UI", 9.5f, FontStyle.Regular);

        // --- Top input bar -------------------------------------------------
        var topPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(8, 8, 8, 8),
            WrapContents = false,
        };

        var lblTarget = new Label { Text = "対象ホスト / IP:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 8, 4, 0) };
        _txtTarget = new TextBox { Width = 260, Margin = new Padding(0, 3, 12, 0), Text = "8.8.8.8" };
        _txtTarget.KeyDown += (object? _, KeyEventArgs e) =>
        {
            if (e.KeyCode == Keys.Enter && _btnStart!.Enabled)
            {
                e.SuppressKeyPress = true;
                StartTraceroute();
            }
        };

        var lblMaxHops = new Label { Text = "最大ホップ数:", AutoSize = true, Margin = new Padding(0, 8, 4, 0) };
        _numMaxHops = new NumericUpDown { Minimum = 1, Maximum = 64, Value = 30, Width = 55, Margin = new Padding(0, 3, 12, 0) };

        var lblTimeout = new Label { Text = "タイムアウト(ms):", AutoSize = true, Margin = new Padding(0, 8, 4, 0) };
        _numTimeout = new NumericUpDown { Minimum = 200, Maximum = 10000, Increment = 100, Value = 3000, Width = 65, Margin = new Padding(0, 3, 12, 0) };

        var lblProbes = new Label { Text = "試行回数:", AutoSize = true, Margin = new Padding(0, 8, 4, 0) };
        _numProbes = new NumericUpDown { Minimum = 1, Maximum = 6, Value = 3, Width = 45, Margin = new Padding(0, 3, 12, 0) };

        _btnStart = new Button { Text = "開始", Width = 80, Margin = new Padding(4, 2, 4, 0) };
        _btnStart.Click += (_, _) => StartTraceroute();

        _btnStop = new Button { Text = "中止", Width = 80, Margin = new Padding(0, 2, 0, 0), Enabled = false };
        _btnStop.Click += (_, _) => _cts?.Cancel();

        topPanel.Controls.AddRange(new Control[]
        {
            lblTarget, _txtTarget,
            lblMaxHops, _numMaxHops,
            lblTimeout, _numTimeout,
            lblProbes, _numProbes,
            _btnStart, _btnStop,
        });

        // --- Split: visualizer (top) / grid (bottom) -----------------------
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterWidth = 6,
        };

        _visualizer = new PathVisualizerControl { Dock = DockStyle.Fill };
        split.Panel1.Controls.Add(_visualizer);

        _dgvHops = BuildGrid();
        split.Panel2.Controls.Add(_dgvHops);

        // --- Status bar ------------------------------------------------------
        var statusStrip = new StatusStrip();
        _statusLabel = new ToolStripStatusLabel { Text = "待機中", Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        _progressBar = new ToolStripProgressBar { Style = ProgressBarStyle.Marquee, Visible = false, Width = 150 };
        statusStrip.Items.Add(_statusLabel);
        statusStrip.Items.Add(_progressBar);

        Controls.Add(split);
        Controls.Add(topPanel);
        Controls.Add(statusStrip);

        split.BringToFront();

        Shown += (_, _) =>
        {
            split.SplitterDistance = Math.Max(160, (int)(split.Height * 0.42));
        };

        FormClosing += (_, _) => _cts?.Cancel();
    }

    private static DataGridView BuildGrid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = SystemColors.Window,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
        };

        grid.Columns[grid.Columns.Add("Hop", "#")].FillWeight = 6;
        grid.Columns[grid.Columns.Add("Address", "IP アドレス")].FillWeight = 16;
        grid.Columns[grid.Columns.Add("Hostname", "ホスト名")].FillWeight = 26;
        grid.Columns[grid.Columns.Add("Rtt1", "試行1")].FillWeight = 10;
        grid.Columns[grid.Columns.Add("Rtt2", "試行2")].FillWeight = 10;
        grid.Columns[grid.Columns.Add("Rtt3", "試行3")].FillWeight = 10;
        grid.Columns[grid.Columns.Add("Avg", "平均 RTT")].FillWeight = 12;
        grid.Columns[grid.Columns.Add("Status", "状態")].FillWeight = 12;

        return grid;
    }

    private void StartTraceroute()
    {
        string target = _txtTarget.Text.Trim();
        if (string.IsNullOrEmpty(target))
        {
            MessageBox.Show(this, "対象のホスト名または IP アドレスを入力してください。", "入力エラー",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _dgvHops.Rows.Clear();
        _visualizer.Clear();

        _btnStart.Enabled = false;
        _btnStop.Enabled = true;
        _txtTarget.Enabled = false;
        _numMaxHops.Enabled = false;
        _numTimeout.Enabled = false;
        _numProbes.Enabled = false;
        _progressBar.Visible = true;
        _statusLabel.Text = $"'{target}' へのルートを調査中...";

        var engine = new TracerouteEngine
        {
            MaxHops = (int)_numMaxHops.Value,
            TimeoutMs = (int)_numTimeout.Value,
            ProbesPerHop = (int)_numProbes.Value,
        };

        var progress = new Progress<HopResult>(OnHopReported);

        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        _ = RunTracerouteAsync(engine, target, progress, token);
    }

    private async Task RunTracerouteAsync(TracerouteEngine engine, string target, IProgress<HopResult> progress, CancellationToken token)
    {
        try
        {
            await engine.RunAsync(target, progress, token).ConfigureAwait(true);
            if (!token.IsCancellationRequested)
            {
                _statusLabel.Text = "トレース完了";
            }
        }
        catch (OperationCanceledException)
        {
            _statusLabel.Text = "中止しました";
        }
        catch (Exception ex)
        {
            _statusLabel.Text = "エラーが発生しました";
            MessageBox.Show(this, ex.Message, "トレースエラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _btnStart.Enabled = true;
            _btnStop.Enabled = false;
            _txtTarget.Enabled = true;
            _numMaxHops.Enabled = true;
            _numTimeout.Enabled = true;
            _numProbes.Enabled = true;
            _progressBar.Visible = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    private void OnHopReported(HopResult hop)
    {
        _visualizer.SetOrUpdateHop(hop);

        string[] rttTexts = new string[3];
        for (int i = 0; i < 3; i++)
        {
            rttTexts[i] = i < hop.RoundTripsMs.Count
                ? (hop.RoundTripsMs[i] is { } v ? $"{v} ms" : "要求時間切れ")
                : string.Empty;
        }

        string statusText = hop.Status switch
        {
            HopStatus.TimedOut => "応答なし",
            HopStatus.Success when hop.IsDestination => "到達",
            HopStatus.Success => "OK",
            _ => "-",
        };

        int rowIndex = _dgvHops.Rows.Add(
            hop.HopNumber,
            hop.DisplayAddress,
            hop.DisplayHostname,
            rttTexts[0],
            rttTexts[1],
            rttTexts[2],
            hop.AverageRtt is { } avg ? $"{avg:F1} ms" : "-",
            statusText);

        if (hop.IsDestination)
        {
            _dgvHops.Rows[rowIndex].DefaultCellStyle.BackColor = Color.FromArgb(223, 240, 216);
        }
        else if (hop.Status == HopStatus.TimedOut)
        {
            _dgvHops.Rows[rowIndex].DefaultCellStyle.ForeColor = Color.Gray;
        }

        _dgvHops.FirstDisplayedScrollingRowIndex = rowIndex;
    }
}
