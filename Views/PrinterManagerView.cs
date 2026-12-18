using System.Text;
using TienIchCaiWinAdminLTE.Services;
using TienIchCaiWinAdminLTE.Theme;

namespace TienIchCaiWinAdminLTE.Views;

public sealed class PrinterManagerView : Panel
{
    private readonly AdminLtePalette _palette;
    private readonly DataGridView _grid = new();
    private readonly TextBox _printerName = new();
    private readonly TextBox _printerIp = new();
    private readonly ComboBox _driverName = new();
    private readonly TextBox _logBox = new();

    public PrinterManagerView(AdminLtePalette palette)
    {
        _palette = palette;
        Dock = DockStyle.Fill;
        BackColor = palette.ContentBg;
        Padding = new Padding(0, 4, 0, 8);
        AutoScroll = true;

        var card = new Panel
        {
            Dock = DockStyle.Top,
            Height = 210,
            BackColor = palette.CardBg,
            Padding = new Padding(16)
        };

        var title = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Text = "Quản lý Máy in",
            Font = new Font("Segoe UI Semibold", 11f, FontStyle.Regular),
            ForeColor = palette.TextPrimary
        };

        var form = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 90,
            ColumnCount = 4,
            BackColor = palette.CardBg
        };
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));

        _printerName.Font = new Font("Segoe UI", 9.5f);
        _printerIp.Font = new Font("Segoe UI", 9.5f);
        _driverName.Font = new Font("Segoe UI", 9.5f);
        _driverName.DropDownStyle = ComboBoxStyle.DropDown;
        var printerSettings = AppSettingsService.Load();
        _printerName.Text = printerSettings.PrinterName;
        _printerIp.Text = printerSettings.PrinterIp;
        _printerName.TextChanged += (_, _) => SavePrinterSettings();
        _printerIp.TextChanged += (_, _) => SavePrinterSettings();
        _driverName.TextChanged += (_, _) => SavePrinterSettings();
        _driverName.SelectedIndexChanged += (_, _) =>
        {
            SavePrinterSettings();
        };

        form.Controls.Add(new Label { Text = "Tên máy in", AutoSize = true, ForeColor = palette.TextSecondary, Padding = new Padding(0, 8, 8, 0) }, 0, 0);
        form.Controls.Add(_printerName, 1, 0);
        form.Controls.Add(new Label { Text = "IP máy in", AutoSize = true, ForeColor = palette.TextSecondary, Padding = new Padding(12, 8, 8, 0) }, 2, 0);
        form.Controls.Add(_printerIp, 3, 0);
        form.Controls.Add(new Label { Text = "Driver", AutoSize = true, ForeColor = palette.TextSecondary, Padding = new Padding(0, 12, 8, 0) }, 0, 1);
        form.Controls.Add(_driverName, 1, 1);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            BackColor = palette.CardBg,
            Padding = new Padding(0, 8, 0, 0)
        };
        buttons.Controls.Add(CreateButton("Làm mới", palette.Primary, async () => await RefreshAsync()));
        buttons.Controls.Add(CreateButton("Thêm máy in", palette.Success, async () => await AddPrinterAsync()));
        buttons.Controls.Add(CreateButton("Đổi tên", palette.Info, async () => await RenamePrinterAsync()));
        buttons.Controls.Add(CreateButton("Đặt mặc định", palette.Warning, async () => await SetDefaultAsync()));
        buttons.Controls.Add(CreateButton("Xóa máy in", palette.Danger, async () => await RemovePrinterAsync()));
        buttons.Controls.Add(CreateButton("Mở Devices & Printers", palette.Info, () => SystemCommandService.LaunchShell("control", "printers")));

        card.Controls.Add(buttons);
        card.Controls.Add(form);
        card.Controls.Add(title);

        ConfigureGrid(palette);
        _logBox.Dock = DockStyle.Fill;
        _logBox.Multiline = true;
        _logBox.ReadOnly = true;
        _logBox.ScrollBars = ScrollBars.Vertical;
        _logBox.BorderStyle = BorderStyle.FixedSingle;
        _logBox.Font = new Font("Consolas", 9f);
        _logBox.BackColor = palette.IsDark ? Color.FromArgb(20, 23, 27) : Color.FromArgb(248, 249, 250);
        _logBox.ForeColor = palette.TextPrimary;

        var listCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = palette.CardBg,
            Padding = new Padding(16)
        };
        listCard.Controls.Add(_logBox);
        listCard.Controls.Add(_grid);

        Controls.Add(listCard);
        Controls.Add(card);
        _ = RefreshAsync();
    }

    private Button CreateButton(string text, Color accent, Delegate action)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 36,
            Margin = new Padding(0, 0, 8, 8),
            Padding = new Padding(12, 0, 12, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = accent,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 9f),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;

        if (action is Func<Task> taskAction)
        {
            button.Click += async (_, _) =>
            {
                button.Enabled = false;
                try { await taskAction(); }
                finally { button.Enabled = true; }
            };
        }
        else if (action is Action actionHandler)
        {
            button.Click += (_, _) => actionHandler();
        }

        return button;
    }

    private void ConfigureGrid(AdminLtePalette palette)
    {
        _grid.Dock = DockStyle.Top;
        _grid.Height = 260;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.RowHeadersVisible = false;
        _grid.BackgroundColor = palette.CardBg;
        _grid.BorderStyle = BorderStyle.None;
        _grid.ColumnHeadersHeight = 32;
        _grid.Columns.Add("Name", "Tên máy in");
        _grid.Columns.Add("Port", "Cổng");
        _grid.Columns.Add("Driver", "Driver");
        _grid.Columns.Add("Network", "Mạng");
        _grid.Columns.Add("Shared", "Chia sẻ");
        _grid.Columns.Add("Default", "Mặc định");
        _grid.SelectionChanged += (_, _) =>
        {
            if (_grid.SelectedRows.Count == 0) return;
            var row = _grid.SelectedRows[0];
            _printerName.Text = row.Cells["Name"].Value?.ToString() ?? "";
        };
    }

    private async Task RefreshAsync()
    {
        AppendLog(">>> Đang tải danh sách máy in và driver...");

        var printerScript = @"
$items = Get-CimInstance Win32_Printer | Select-Object Name,PortName,DriverName,Network,Shared,Default
$items | ConvertTo-Json -Compress
";
        var (_, printerOutput) = await RunPowerShellAsync(printerScript);
        _grid.Rows.Clear();
        if (!string.IsNullOrWhiteSpace(printerOutput))
        {
            try
            {
                using var document = System.Text.Json.JsonDocument.Parse(printerOutput.Trim());
                var root = document.RootElement;
                var items = root.ValueKind == System.Text.Json.JsonValueKind.Array ? root.EnumerateArray() : GetSingleItem(root);
                foreach (var item in items)
                {
                    string name = item.TryGetProperty("Name", out var n) ? n.ToString() : "";
                    string port = item.TryGetProperty("PortName", out var p) ? p.ToString() : "";
                    string driver = item.TryGetProperty("DriverName", out var d) ? d.ToString() : "";
                    string network = item.TryGetProperty("Network", out var nw) ? (nw.ValueKind == System.Text.Json.JsonValueKind.True ? "Có" : "Không") : "Không";
                    string shared = item.TryGetProperty("Shared", out var sh) ? (sh.ValueKind == System.Text.Json.JsonValueKind.True ? "Có" : "Không") : "Không";
                    string isDefault = item.TryGetProperty("Default", out var df) ? (df.ValueKind == System.Text.Json.JsonValueKind.True ? "Có" : "Không") : "Không";
                    _grid.Rows.Add(name, port, driver, network, shared, isDefault);
                }
            }
            catch (System.Text.Json.JsonException ex)
            {
                AppendLog("[LỖI] Không thể đọc danh sách máy in: " + ex.Message);
            }
        }

        var driverScript = "Get-PrinterDriver | Sort-Object Name | Select-Object -ExpandProperty Name";
        var (_, driverOutput) = await RunPowerShellAsync(driverScript);
        _driverName.Items.Clear();
        string savedDriver = AppSettingsService.Load().PrinterDriver;
        foreach (var line in driverOutput.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            string driver = line.Trim();
            if (driver.Length > 0) _driverName.Items.Add(driver);
        }

        if (_driverName.Items.Count > 0)
        {
            int savedIndex = _driverName.Items.IndexOf(savedDriver);
            _driverName.SelectedIndex = savedIndex >= 0 ? savedIndex : 0;
        }

        AppendLog($"[OK] Tìm thấy {_grid.Rows.Count} máy in.");
    }

    private static System.Collections.Generic.IEnumerable<System.Text.Json.JsonElement> GetSingleItem(System.Text.Json.JsonElement item)
    {
        yield return item;
    }

    private async Task AddPrinterAsync()
    {
        string name = _printerName.Text.Trim();
        string ip = _printerIp.Text.Trim();
        string driver = _driverName.Text.Trim();
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(ip) || string.IsNullOrWhiteSpace(driver))
        {
            AppendLog("[LƯU Ý] Nhập đầy đủ Tên máy in, IP máy in và Driver.");
            return;
        }

        if (!System.Net.IPAddress.TryParse(ip, out _))
        {
            AppendLog("[LƯU Ý] Địa chỉ IP không hợp lệ.");
            return;
        }

        string script = $@"
$portName = '{Escape(ip)}'
$printerName = '{Escape(name)}'
$driverName = '{Escape(driver)}'
if (-not (Get-PrinterPort -Name $portName -ErrorAction SilentlyContinue)) {{
    Add-PrinterPort -Name $portName -PrinterHostAddress $portName
}}
if (Get-Printer -Name $printerName -ErrorAction SilentlyContinue) {{
    Remove-Printer -Name $printerName
}}
Add-Printer -Name $printerName -DriverName $driverName -PortName $portName
";
        var (code, output) = await RunPowerShellAsync(script);
        AppendLog(code == 0 ? "[OK] Đã thêm/cập nhật máy in." : "[LỖI] Không thể thêm máy in.");
        AppendProcessOutput(output);
        await RefreshAsync();
    }

    private async Task RenamePrinterAsync()
    {
        string oldName = GetSelectedPrinterName();
        string newName = _printerName.Text.Trim();
        if (string.IsNullOrWhiteSpace(oldName) || string.IsNullOrWhiteSpace(newName))
        {
            AppendLog("[LƯU Ý] Chọn máy in và nhập tên mới.");
            return;
        }
        if (oldName.Equals(newName, StringComparison.OrdinalIgnoreCase))
            return;

        string script = $"Rename-Printer -Name '{Escape(oldName)}' -NewName '{Escape(newName)}'";
        var (code, output) = await RunPowerShellAsync(script);
        AppendLog(code == 0 ? "[OK] Đã đổi tên máy in." : "[LỖI] Không thể đổi tên máy in.");
        AppendProcessOutput(output);
        await RefreshAsync();
    }

    private async Task SetDefaultAsync()
    {
        string name = GetSelectedPrinterName();
        if (string.IsNullOrWhiteSpace(name))
        {
            AppendLog("[LƯU Ý] Chọn máy in để đặt làm mặc định.");
            return;
        }
        string script = $@"
$printer = Get-CimInstance Win32_Printer -Filter ""Name='{Escape(name.Replace("'", "''"))}'""
if ($null -ne $printer) {{ $printer.SetDefaultPrinter() | Out-Null }}
";
        var (code, output) = await RunPowerShellAsync(script);
        AppendLog(code == 0 ? "[OK] Đã đặt máy in mặc định." : "[LỖI] Không thể đặt máy in mặc định.");
        AppendProcessOutput(output);
        await RefreshAsync();
    }

    private async Task RemovePrinterAsync()
    {
        string name = GetSelectedPrinterName();
        if (string.IsNullOrWhiteSpace(name))
        {
            AppendLog("[LƯU Ý] Chọn máy in cần xóa.");
            return;
        }
        if (MessageBox.Show($"Xóa máy in \"{name}\"?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        string script = $"Remove-Printer -Name '{Escape(name)}'";
        var (code, output) = await RunPowerShellAsync(script);
        AppendLog(code == 0 ? "[OK] Đã xóa máy in." : "[LỖI] Không thể xóa máy in.");
        AppendProcessOutput(output);
        await RefreshAsync();
    }

    private string GetSelectedPrinterName()
    {
        return _grid.SelectedRows.Count > 0
            ? _grid.SelectedRows[0].Cells["Name"].Value?.ToString() ?? ""
            : "";
    }

    private async Task<(int ExitCode, string Output)> RunPowerShellAsync(string script)
    {
        byte[] scriptBytes = Encoding.Unicode.GetBytes(script);
        string encoded = Convert.ToBase64String(scriptBytes);
        return await SystemCommandService.RunProcessAsync(
            "powershell",
            $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encoded}",
            AppendLog);
    }

    private void AppendProcessOutput(string output)
    {
        if (!string.IsNullOrWhiteSpace(output))
            AppendLog(output.Trim());
    }

    private static string Escape(string value) => value.Replace("'", "''");

    private void SavePrinterSettings()
    {
        var settings = AppSettingsService.Load();
        settings.PrinterName = _printerName.Text.Trim();
        settings.PrinterIp = _printerIp.Text.Trim();
        settings.PrinterDriver = _driverName.Text.Trim();
        AppSettingsService.Save(settings);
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
