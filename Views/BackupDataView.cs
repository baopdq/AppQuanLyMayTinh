using TienIchCaiWinAdminLTE.Services;
using TienIchCaiWinAdminLTE.Theme;

namespace TienIchCaiWinAdminLTE.Views;

public sealed class BackupDataView : Panel
{
    private readonly AdminLtePalette _palette;
    private readonly TextBox _destination = new();
    private readonly TextBox _logBox = new();
    private readonly Dictionary<string, CheckBox> _folderOptions = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, CheckBox> _softwareOptions = new(StringComparer.OrdinalIgnoreCase);
    private readonly CheckedListBox _profileFolders = new();
    private readonly TreeView _destinationTree = new();
    private readonly Button _startButton;
    private readonly Button _cancelButton;
    private CancellationTokenSource? _backupCancellation;
    private string _backupRootCreated = "";

    public BackupDataView(AdminLtePalette palette)
    {
        _palette = palette;
        Dock = DockStyle.Fill;
        BackColor = palette.ContentBg;
        Padding = new Padding(0, 4, 0, 8);
        AutoScroll = true;

        var card = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = palette.CardBg,
            Padding = new Padding(16)
        };

        var title = new Label
        {
            Dock = DockStyle.Top,
            Height = 30,
            Text = "Sao lưu Dữ liệu",
            Font = new Font("Segoe UI Semibold", 11f),
            ForeColor = palette.TextPrimary
        };

        var description = new Label
        {
            Dock = DockStyle.Top,
            Height = 48,
            Text = "Các thư mục trong C:\\Users\\<tên người dùng> được hiển thị tự động.\nChọn thư mục cần sao lưu, rồi chọn ổ hoặc thư mục đích.",
            Font = new Font("Segoe UI", 9f),
            ForeColor = palette.TextSecondary
        };

        string profilePath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        var profileBrowser = new Panel
        {
            Dock = DockStyle.Top,
            Height = 260,
            BackColor = palette.CardBg,
            Padding = new Padding(0, 8, 0, 8)
        };

        var profileLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 26,
            Text = $"Thư mục người dùng: {profilePath}",
            Font = new Font("Segoe UI Semibold", 9f),
            ForeColor = palette.TextPrimary
        };

        var profileActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 38,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = palette.CardBg
        };

        var selectAllButton = CreateButton("Chọn tất cả", palette.Info);
        selectAllButton.Click += (_, _) =>
        {
            for (int i = 0; i < _profileFolders.Items.Count; i++)
                _profileFolders.SetItemChecked(i, true);
        };

        var clearButton = CreateButton("Bỏ chọn", palette.TileBg);
        clearButton.ForeColor = palette.TextPrimary;
        clearButton.Click += (_, _) =>
        {
            for (int i = 0; i < _profileFolders.Items.Count; i++)
                _profileFolders.SetItemChecked(i, false);
        };

        profileActions.Controls.Add(selectAllButton);
        profileActions.Controls.Add(clearButton);

        _profileFolders.Dock = DockStyle.Fill;
        _profileFolders.CheckOnClick = true;
        _profileFolders.BorderStyle = BorderStyle.FixedSingle;
        _profileFolders.BackColor = palette.IsDark ? Color.FromArgb(20, 23, 27) : Color.FromArgb(248, 249, 250);
        _profileFolders.ForeColor = palette.TextPrimary;
        _profileFolders.Font = new Font("Segoe UI", 9.5f);

        foreach (var folder in GetUserFolderOptions())
        {
            int index = _profileFolders.Items.Add(folder.Label);
            _profileFolders.Items[index] = folder.Label;
            _profileFolders.Tag = profilePath;
            _folderOptions[folder.Key] = new CheckBox { Checked = true, Text = folder.Label };
            _profileFolders.SetItemChecked(index, true);
        }

        profileBrowser.Controls.Add(_profileFolders);
        profileBrowser.Controls.Add(profileActions);
        profileBrowser.Controls.Add(profileLabel);

        var destinationPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 190,
            BackColor = palette.CardBg,
            Padding = new Padding(0, 8, 0, 8)
        };

        var destinationTreeLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 24,
            Text = "Cây thư mục đích",
            Font = new Font("Segoe UI Semibold", 9f),
            ForeColor = palette.TextPrimary
        };

        _destinationTree.Dock = DockStyle.Fill;
        _destinationTree.BorderStyle = BorderStyle.FixedSingle;
        _destinationTree.BackColor = palette.IsDark ? Color.FromArgb(20, 23, 27) : Color.FromArgb(248, 249, 250);
        _destinationTree.ForeColor = palette.TextPrimary;
        _destinationTree.BeforeExpand += DestinationTree_BeforeExpand;
        _destinationTree.AfterSelect += (_, _) =>
        {
            if (_destinationTree.SelectedNode?.Tag is not string selectedPath)
                return;
            _destination.Text = Path.Combine(selectedPath, $"Backup_{DateTime.Now:yyyyMMdd_HHmm}");
        };
        LoadDestinationDrives();

        var destinationRow = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 40,
            ColumnCount = 3,
            BackColor = palette.CardBg
        };
        destinationRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        destinationRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        destinationRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));

        var destinationLabel = new Label
        {
            Text = "Thư mục đích",
            ForeColor = palette.TextSecondary,
            TextAlign = ContentAlignment.MiddleLeft,
            Dock = DockStyle.Fill
        };
        _destination.Text = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            "Backup_" + DateTime.Now.ToString("yyyyMMdd_HHmm"));
        _destination.Font = new Font("Segoe UI", 9f);

        var browseButton = CreateButton("Chọn...", palette.Info);
        browseButton.Click += (_, _) =>
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = "Chọn thư mục gốc để lưu bản sao lưu",
                UseDescriptionForTitle = true
            };
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                _destination.Text = Path.Combine(dialog.SelectedPath, $"Backup_{DateTime.Now:yyyyMMdd_HHmm}");
            }
        };

        destinationPanel.Controls.Add(_destinationTree);
        destinationPanel.Controls.Add(destinationRow);
        destinationPanel.Controls.Add(destinationTreeLabel);

        destinationRow.Controls.Add(destinationLabel, 0, 0);
        destinationRow.Controls.Add(_destination, 1, 0);
        destinationRow.Controls.Add(browseButton, 2, 0);

        var actionRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = palette.CardBg,
            Margin = new Padding(0, 8, 0, 8)
        };

        _startButton = CreateButton("Sao lưu dữ liệu", palette.Success);
        _startButton.Click += async (_, _) => await StartBackupAsync();

        _cancelButton = CreateButton("Hủy sao lưu", palette.Danger);
        _cancelButton.Enabled = false;
        _cancelButton.Click += async (_, _) => await CancelBackupAsync();

        actionRow.Controls.Add(_startButton);
        actionRow.Controls.Add(_cancelButton);

        card.Controls.Add(actionRow);
        card.Controls.Add(destinationPanel);
        card.Controls.Add(profileBrowser);
        card.Controls.Add(description);
        card.Controls.Add(title);

        _logBox.Dock = DockStyle.Fill;
        _logBox.Multiline = true;
        _logBox.ReadOnly = true;
        _logBox.ScrollBars = ScrollBars.Vertical;
        _logBox.BorderStyle = BorderStyle.FixedSingle;
        _logBox.Font = new Font("Consolas", 9f);
        _logBox.BackColor = palette.IsDark ? Color.FromArgb(20, 23, 27) : Color.FromArgb(248, 249, 250);
        _logBox.ForeColor = palette.TextPrimary;

        var logCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = palette.CardBg,
            Padding = new Padding(16)
        };
        logCard.Controls.Add(_logBox);

        Controls.Add(logCard);
        Controls.Add(card);
    }

    private Panel CreateOptionsPanel(
        string title,
        IReadOnlyList<(string Label, string Key)> options,
        Dictionary<string, CheckBox> storage,
        ISet<string>? initiallyChecked = null)
    {
        var panel = new Panel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = _palette.CardBg,
            Padding = new Padding(0, 4, 12, 8)
        };

        var titleLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Text = title,
            Font = new Font("Segoe UI Semibold", 9.5f),
            ForeColor = _palette.TextPrimary
        };
        panel.Controls.Add(titleLabel);

        var list = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 172,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = _palette.CardBg
        };

        foreach (var option in options)
        {
            var check = new CheckBox
            {
                Text = option.Label,
                Checked = initiallyChecked is null || initiallyChecked.Contains(option.Key),
                AutoSize = true,
                Margin = new Padding(0, 4, 12, 4),
                ForeColor = _palette.TextPrimary
            };
            storage[option.Key] = check;
            list.Controls.Add(check);
        }
        panel.Controls.Add(list);
        return panel;
    }

    private static IReadOnlyList<(string Label, string Key)> GetUserFolderOptions()
    {
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        try
        {
            return Directory.EnumerateDirectories(profile)
                .OrderBy(Path.GetFileName, StringComparer.CurrentCultureIgnoreCase)
                .Select(path => (Path.GetFileName(path), path))
                .ToArray();
        }
        catch (UnauthorizedAccessException)
        {
            return [];
        }
        catch (IOException)
        {
            return [];
        }
    }

    private Button CreateButton(string text, Color color)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 36,
            Padding = new Padding(12, 0, 12, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = color,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 9f),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private async Task StartBackupAsync()
    {
        var folderByName = GetUserFolderOptions()
            .ToDictionary(x => x.Label, x => x.Key, StringComparer.OrdinalIgnoreCase);
        var selectedFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < _profileFolders.Items.Count; i++)
        {
            if (!_profileFolders.GetItemChecked(i))
                continue;

            string folderName = _profileFolders.Items[i]?.ToString() ?? "";
            if (folderByName.TryGetValue(folderName, out string? folderPath))
                selectedFolders.Add(folderPath);
        }

        var selectedSoftware = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (selectedFolders.Count == 0)
        {
            AppendLog("[LƯU Ý] Chưa chọn thư mục cần sao lưu.");
            return;
        }

        string destination = _destination.Text.Trim();
        if (string.IsNullOrWhiteSpace(destination))
        {
            AppendLog("[LƯU Ý] Chưa chọn thư mục đích.");
            return;
        }

        _startButton.Enabled = false;
        _cancelButton.Enabled = true;
        _backupCancellation?.Dispose();
        _backupCancellation = new CancellationTokenSource();
        _backupRootCreated = destination;
        try
        {
            Directory.CreateDirectory(destination);
            AppendLog(">>> Bắt đầu sao lưu...");
            await SystemCommandService.BackupUserAndSoftwareFilesAsync(
                destination,
                AppendLog,
                selectedFolders,
                selectedSoftware,
                selectedUserFolders: selectedFolders,
                cancellationToken: _backupCancellation.Token);
            AppendLog($"[OK] Hoàn tất. Dữ liệu lưu tại: {destination}");
        }
        catch (OperationCanceledException)
        {
            AppendLog("[ĐÃ HỦY] Sao lưu đã dừng.");
        }
        catch (Exception ex)
        {
            AppendLog("[LỖI] " + ex.Message);
        }
        finally
        {
            _startButton.Enabled = true;
            _cancelButton.Enabled = false;
            _backupCancellation?.Dispose();
            _backupCancellation = null;
        }
    }

    private void LoadDestinationDrives()
    {
        _destinationTree.Nodes.Clear();
        foreach (var drive in DriveInfo.GetDrives().Where(x => x.IsReady))
        {
            var node = new TreeNode($"{drive.Name} ({FormatDriveSize(drive.TotalFreeSpace)} trống)")
            {
                Tag = drive.RootDirectory.FullName,
                Nodes = { new TreeNode("Đang tải...") }
            };
            _destinationTree.Nodes.Add(node);
        }
    }

    private void DestinationTree_BeforeExpand(object? sender, TreeViewCancelEventArgs e)
    {
        if (e.Node?.Tag is not string path)
            return;

        e.Node.Nodes.Clear();
        try
        {
            foreach (string directory in Directory.EnumerateDirectories(path)
                .OrderBy(Path.GetFileName, StringComparer.CurrentCultureIgnoreCase)
                .Take(500))
            {
                var child = new TreeNode(Path.GetFileName(directory))
                {
                    Tag = directory
                };
                try
                {
                    if (Directory.EnumerateDirectories(directory).Any())
                        child.Nodes.Add("Đang tải...");
                }
                catch
                {
                }
                e.Node.Nodes.Add(child);
            }
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (IOException)
        {
        }
    }

    private static string FormatDriveSize(long bytes)
    {
        double gb = bytes / 1024d / 1024d / 1024d;
        return $"{gb:0.0} GB";
    }

    private async Task CancelBackupAsync()
    {
        if (_backupCancellation is null)
            return;

        var confirm = MessageBox.Show(
            "Hủy sao lưu và hoàn tác thư mục đích đã tạo trong phiên này?",
            "Hủy sao lưu",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes)
            return;

        _backupCancellation.Cancel();
        await Task.Delay(100);

        if (!string.IsNullOrWhiteSpace(_backupRootCreated)
            && IsBackupRootSafeToDelete(_backupRootCreated))
        {
            try
            {
                Directory.Delete(_backupRootCreated, true);
                AppendLog("[ĐÃ HOÀN TÁC] Đã hủy và xóa thư mục đích vừa tạo.");
                _backupRootCreated = "";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                AppendLog($"[LƯU Ý] Không thể xóa toàn bộ thư mục đích: {ex.Message}");
            }
        }
    }

    private static bool IsBackupRootSafeToDelete(string path)
    {
        string fullPath = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string name = Path.GetFileName(fullPath);
        return name.StartsWith("Backup_", StringComparison.OrdinalIgnoreCase);
    }

    private async Task StartRestoreAsync()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Chọn thư mục gốc chứa bản sao lưu cần khôi phục",
            UseDescriptionForTitle = true
        };
        if (dialog.ShowDialog() != DialogResult.OK)
            return;

        var selectedFolders = _folderOptions
            .Where(x => x.Value.Checked)
            .Select(x => x.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var selectedSoftware = _softwareOptions
            .Where(x => x.Value.Checked)
            .Select(x => x.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (selectedSoftware.Contains("AllApplications"))
        {
            selectedSoftware.Remove("AllApplications");
            selectedSoftware.UnionWith(["Zalo", "Chrome", "Edge", "Firefox", "Discord", "Teams", "Telegram", "Notion", "Obsidian"]);
        }

        if (selectedFolders.Count == 0 && selectedSoftware.Count == 0)
        {
            AppendLog("[LƯU Ý] Chưa chọn thư mục hoặc phần mềm cần khôi phục.");
            return;
        }

        var confirm = MessageBox.Show(
            "Khôi phục có thể ghi đè dữ liệu hiện tại. Bạn có muốn tiếp tục không?",
            "Xác nhận khôi phục",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes)
            return;

        _startButton.Enabled = false;
        try
        {
            AppendLog(">>> Bắt đầu khôi phục...");
            await SystemCommandService.RestoreBackupAsync(
                dialog.SelectedPath,
                AppendLog,
                selectedFolders,
                selectedSoftware);
            AppendLog("[OK] Hoàn tất khôi phục.");
        }
        catch (Exception ex)
        {
            AppendLog("[LỖI] " + ex.Message);
        }
        finally
        {
            _startButton.Enabled = true;
        }
    }

    private async Task StartMoveAppDataAsync()
    {
        var selectedSoftware = _softwareOptions
            .Where(x => x.Value.Checked)
            .Select(x => x.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (selectedSoftware.Contains("AllApplications"))
        {
            selectedSoftware.Remove("AllApplications");
            selectedSoftware.UnionWith(["Zalo", "Chrome", "Edge", "Firefox", "Discord", "Teams", "Telegram", "Notion", "Obsidian"]);
        }
        selectedSoftware.Remove("Installers");

        if (selectedSoftware.Count == 0)
        {
            AppendLog("[LƯU Ý] Chưa chọn phần mềm cần chuyển dữ liệu.");
            return;
        }

        using var dialog = new FolderBrowserDialog
        {
            Description = "Chọn ổ/ thư mục đích để lưu dữ liệu ứng dụng",
            UseDescriptionForTitle = true
        };
        if (dialog.ShowDialog() != DialogResult.OK)
            return;

        var confirm = MessageBox.Show(
            "Hãy đóng toàn bộ phần mềm đã chọn trước khi chuyển dữ liệu. App sẽ sao lưu dữ liệu sang ổ đích, xóa thư mục gốc và tạo liên kết thư mục tại chỗ. Tiếp tục?",
            "Xác nhận chuyển dữ liệu ứng dụng",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes)
            return;

        _startButton.Enabled = false;
        try
        {
            AppendLog(">>> Bắt đầu chuyển dữ liệu ứng dụng sang ổ khác...");
            await SystemCommandService.MoveAppDataToDriveAsync(
                dialog.SelectedPath,
                selectedSoftware,
                AppendLog);
            AppendLog("[OK] Hoàn tất chuyển dữ liệu ứng dụng.");
        }
        catch (Exception ex)
        {
            AppendLog("[LỖI] " + ex.Message);
        }
        finally
        {
            _startButton.Enabled = true;
        }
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
