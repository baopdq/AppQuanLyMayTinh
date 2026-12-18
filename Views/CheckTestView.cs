using System.Media;
using TienIchCaiWinAdminLTE.Services;
using TienIchCaiWinAdminLTE.Theme;

namespace TienIchCaiWinAdminLTE.Views;

public sealed class CheckTestView : Panel
{
    private readonly Label _lblKeyStatus;
    private readonly Label _lblKeyHistory;
    private readonly TextBox _logBox;
    private readonly List<string> _recentKeys = new();

    public CheckTestView(AdminLtePalette palette)
    {
        Dock = DockStyle.Fill;
        BackColor = palette.ContentBg;
        AutoScroll = true;

        var card = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = palette.CardBg,
            Padding = new Padding(18)
        };

        var title = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Text = "Check - Test phần cứng (Màn hình, Bàn phím, Loa, Pin & Mạng)",
            Font = new Font("Segoe UI Semibold", 11f, FontStyle.Regular),
            ForeColor = palette.TextPrimary
        };

        var btnRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(0, 10, 0, 10),
            BackColor = palette.CardBg
        };

        btnRow.Controls.Add(MakeBtn("Test Điểm chết Màn hình", palette.Primary, OpenScreenTest));
        btnRow.Controls.Add(MakeBtn("Test Âm thanh (Beep/System)", palette.Success, TestAudio));
        btnRow.Controls.Add(MakeBtn("Tạo Báo cáo Pin (Battery Report)", palette.Warning, async () => await RunBatteryReportAsync()));
        btnRow.Controls.Add(MakeBtn("Kiểm tra Mạng (Ping 8.8.8.8)", palette.Info, async () => await RunPingTestAsync()));

        var keyBox = new Panel
        {
            Dock = DockStyle.Top,
            Height = 110,
            BackColor = palette.TileBg,
            Padding = new Padding(14),
            Margin = new Padding(0, 6, 0, 10)
        };

        _lblKeyStatus = new Label
        {
            Dock = DockStyle.Top,
            Height = 36,
            Text = "Bấm vào khung này rồi nhấn bất kỳ phím nào để kiểm tra bàn phím...",
            Font = new Font("Segoe UI Semibold", 10.5f, FontStyle.Regular),
            ForeColor = palette.Primary,
            Cursor = Cursors.Hand
        };

        _lblKeyHistory = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Lịch sử phím: (chưa có)",
            Font = new Font("Consolas", 9.5f),
            ForeColor = palette.TextSecondary
        };

        var txtKeyCapture = new TextBox
        {
            Location = new Point(-200, -200),
            Size = new Size(10, 10)
        };
        txtKeyCapture.KeyDown += (_, e) =>
        {
            e.SuppressKeyPress = true;
            string name = e.KeyCode.ToString();
            _lblKeyStatus.Text = $"Phím vừa nhấn: {name}  (KeyValue: {e.KeyValue})";
            _recentKeys.Insert(0, name);
            if (_recentKeys.Count > 14) _recentKeys.RemoveAt(_recentKeys.Count - 1);
            _lblKeyHistory.Text = "Lịch sử phím: " + string.Join("  →  ", _recentKeys);
        };
        _lblKeyStatus.Click += (_, _) => txtKeyCapture.Focus();
        keyBox.Click += (_, _) => txtKeyCapture.Focus();

        keyBox.Controls.Add(_lblKeyHistory);
        keyBox.Controls.Add(_lblKeyStatus);
        keyBox.Controls.Add(txtKeyCapture);

        _logBox = new TextBox
        {
            Dock = DockStyle.Top,
            Height = 200,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = palette.IsDark ? Color.FromArgb(20, 23, 27) : Color.FromArgb(248, 249, 250),
            ForeColor = palette.TextPrimary,
            Font = new Font("Consolas", 9.5f)
        };

        card.Controls.Add(_logBox);
        card.Controls.Add(keyBox);
        card.Controls.Add(btnRow);
        card.Controls.Add(title);
        Controls.Add(card);
    }

    private Button MakeBtn(string text, Color bg, Action onClick)
    {
        var btn = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 36,
            Padding = new Padding(12, 0, 12, 0),
            Margin = new Padding(0, 0, 8, 8),
            FlatStyle = FlatStyle.Flat,
            BackColor = bg,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 9f, FontStyle.Regular),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.Click += (_, _) => onClick();
        return btn;
    }

    private static void OpenScreenTest()
    {
        Color[] colors = [Color.Red, Color.Lime, Color.Blue, Color.White, Color.Black, Color.Gray];
        int idx = 0;

        using var f = new Form
        {
            FormBorderStyle = FormBorderStyle.None,
            WindowState = FormWindowState.Maximized,
            BackColor = colors[0],
            TopMost = true,
            KeyPreview = true
        };

        var hint = new Label
        {
            Text = "Click chuột hoặc nhấn Space để đổi màu • Nhấn ESC để thoát",
            AutoSize = true,
            BackColor = Color.FromArgb(140, 0, 0, 0),
            ForeColor = Color.White,
            Padding = new Padding(10, 6, 10, 6),
            Location = new Point(20, 20),
            Font = new Font("Segoe UI", 10f)
        };
        f.Controls.Add(hint);

        void NextColor()
        {
            idx = (idx + 1) % colors.Length;
            f.BackColor = colors[idx];
        }

        f.Click += (_, _) => NextColor();
        hint.Click += (_, _) => NextColor();
        f.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) f.Close();
            else if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Right) NextColor();
        };

        f.ShowDialog();
    }

    private void TestAudio()
    {
        AppendLog(">>> Phát âm thanh kiểm tra loa (SystemAsterisk + Beep)...");
        SystemSounds.Asterisk.Play();
        Task.Run(() =>
        {
            try { Console.Beep(880, 250); Console.Beep(1046, 250); } catch { }
        });
    }

    private async Task RunBatteryReportAsync()
    {
        string outPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "battery-report.html");
        AppendLog($">>> Đang xuất báo cáo pin ra: {outPath}");
        var (code, outText) = await SystemCommandService.RunProcessAsync("powercfg", $"/batteryreport /output \"{outPath}\"", AppendLog);
        if (code == 0 && File.Exists(outPath))
        {
            SystemCommandService.LaunchShell(outPath);
        }
        else if (!string.IsNullOrWhiteSpace(outText))
        {
            AppendLog(outText);
        }
    }

    private async Task RunPingTestAsync()
    {
        AppendLog(">>> Đang kiểm tra kết nối mạng (ping 8.8.8.8)...");
        await SystemCommandService.RunProcessAsync("ping", "-n 4 8.8.8.8", AppendLog);
    }

    private void AppendLog(string line)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => AppendLog(line));
            return;
        }
        _logBox.AppendText(line + Environment.NewLine);
    }
}
