using System.Drawing.Text;
using TienIchCaiWinAdminLTE.Services;
using TienIchCaiWinAdminLTE.Theme;

namespace TienIchCaiWinAdminLTE.Views;

public sealed class DiskManagementView : Panel
{
    private readonly AdminLtePalette _palette;
    private readonly DataGridView _partitionGrid;
    private readonly Panel _mapViewport;
    private readonly Label _statusLabel;
    private readonly Button _refreshButton;
    private readonly Dictionary<string, Label> _statValues = new(StringComparer.Ordinal);
    private readonly List<DiskMapRow> _mapRows = [];
    private List<DiskInventory> _disks = [];

    public DiskManagementView(AdminLtePalette palette, IReadOnlyList<ToolActionButton> partitionWizardActions)
    {
        _palette = palette;
        Dock = DockStyle.Fill;
        BackColor = palette.ContentBg;
        Padding = new Padding(0, 4, 0, 8);

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            BackColor = palette.CardBg,
            Padding = new Padding(16, 8, 12, 8)
        };
        var title = new Label
        {
            Location = new Point(0, 4),
            Size = new Size(420, 24),
            Text = "Phân vùng ổ cứng",
            Font = new Font("Segoe UI Semibold", 11f),
            ForeColor = palette.TextPrimary
        };
        _statusLabel = new Label
        {
            Location = new Point(0, 29),
            Size = new Size(650, 22),
            Text = "Đang đọc thông tin ổ đĩa...",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = palette.TextSecondary,
            AutoEllipsis = true
        };
        _refreshButton = CreateButton("Làm mới", palette.Primary);
        _refreshButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _refreshButton.Click += async (_, _) => await LoadInventoryAsync();
        var partitionWizardButton = CreateButton("Partition Wizard ▾", palette.Warning);
        var partitionWizardMenu = new ContextMenuStrip();
        foreach (var action in partitionWizardActions)
        {
            var menuItem = new ToolStripMenuItem(action.Label);
            menuItem.Click += async (_, _) => await RunPartitionWizardActionAsync(action, menuItem);
            partitionWizardMenu.Items.Add(menuItem);
        }
        partitionWizardButton.ContextMenuStrip = partitionWizardMenu;
        partitionWizardButton.Click += (_, _) => partitionWizardMenu.Show(
            partitionWizardButton,
            new Point(0, partitionWizardButton.Height));
        var openDiskManagementButton = CreateButton("Mở Disk Management", palette.TileBg);
        openDiskManagementButton.ForeColor = palette.TextPrimary;
        openDiskManagementButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        openDiskManagementButton.FlatAppearance.BorderColor = palette.TileBorder;
        openDiskManagementButton.Click += (_, _) => SystemCommandService.LaunchShell("diskmgmt.msc");
        header.Resize += (_, _) =>
        {
            openDiskManagementButton.Location = new Point(header.ClientSize.Width - openDiskManagementButton.Width - 4, 10);
            _refreshButton.Location = new Point(openDiskManagementButton.Left - _refreshButton.Width - 8, 10);
            partitionWizardButton.Location = new Point(_refreshButton.Left - partitionWizardButton.Width - 8, 10);
            int availableTitleWidth = Math.Max(180, partitionWizardButton.Left - 20);
            title.Width = availableTitleWidth;
            _statusLabel.Width = availableTitleWidth;
        };
        header.Controls.Add(title);
        header.Controls.Add(_statusLabel);
        header.Controls.Add(partitionWizardButton);
        header.Controls.Add(_refreshButton);
        header.Controls.Add(openDiskManagementButton);

        var stats = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 76,
            Padding = new Padding(4, 7, 0, 4),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoScroll = true,
            BackColor = palette.ContentBg
        };
        AddStatCard(stats, "Ổ đĩa vật lý", "Disks");
        AddStatCard(stats, "Phân vùng", "Partitions");
        AddStatCard(stats, "Dung lượng ổ đĩa", "Capacity");
        AddStatCard(stats, "Trống (volume đọc được)", "Free");

        _partitionGrid = CreatePartitionGrid(palette);
        _mapViewport = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = palette.ContentBg,
            Padding = new Padding(8, 8, 8, 8)
        };
        _mapViewport.Resize += (_, _) => LayoutDiskMaps();

        var mapHeader = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Padding = new Padding(10, 4, 0, 0),
            Text = "Sơ đồ đĩa và mức sử dụng từng phân vùng",
            Font = new Font("Segoe UI Semibold", 9f),
            ForeColor = palette.TextSecondary,
            BackColor = palette.CardBg
        };

        bool userAdjustedSplitter = false;
        bool adjustingSplitter = false;
        var split = new SplitContainer
        {
            Size = new Size(900, 420),
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            BackColor = palette.ContentBg,
            Panel1MinSize = 90,
            Panel2MinSize = 75,
            SplitterDistance = 238
        };
        split.SizeChanged += (_, _) =>
        {
            if (userAdjustedSplitter)
                return;

            int maximumDistance = split.Height - split.Panel2MinSize - split.SplitterWidth;
            if (maximumDistance < split.Panel1MinSize)
                return;

            int desiredDistance = Math.Clamp(split.Height / 2, split.Panel1MinSize, maximumDistance);
            if (desiredDistance != split.SplitterDistance)
            {
                adjustingSplitter = true;
                try
                {
                    split.SplitterDistance = desiredDistance;
                }
                finally
                {
                    adjustingSplitter = false;
                }
            }
        };
        split.SplitterMoved += (_, _) =>
        {
            if (!adjustingSplitter)
                userAdjustedSplitter = true;
        };
        split.Panel1.Padding = new Padding(0, 4, 0, 4);
        split.Panel1.Controls.Add(_partitionGrid);
        split.Panel2.Controls.Add(_mapViewport);
        split.Panel2.Controls.Add(mapHeader);

        Controls.Add(split);
        Controls.Add(stats);
        Controls.Add(header);
        _ = LoadInventoryAsync();
    }

    private static Button CreateButton(string text, Color background)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Height = 34,
            Padding = new Padding(10, 0, 10, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = background,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 9f),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private void AddStatCard(FlowLayoutPanel parent, string title, string key)
    {
        var value = new Label
        {
            Dock = DockStyle.Fill,
            Text = "—",
            Font = new Font("Segoe UI Semibold", 11f),
            ForeColor = _palette.TextPrimary,
            TextAlign = ContentAlignment.MiddleLeft
        };
        var titleLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 20,
            Text = title,
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = _palette.TextSecondary
        };
        var card = new Panel
        {
            Width = 178,
            Height = 60,
            Margin = new Padding(0, 0, 8, 0),
            Padding = new Padding(10, 5, 8, 5),
            BackColor = _palette.CardBg
        };
        card.Controls.Add(value);
        card.Controls.Add(titleLabel);
        parent.Controls.Add(card);
        _statValues.Add(key, value);
    }

    private static DataGridView CreatePartitionGrid(AdminLtePalette palette)
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
            BackgroundColor = palette.CardBg,
            BorderStyle = BorderStyle.None,
            GridColor = palette.CardBorder,
            Font = new Font("Segoe UI", 8.5f),
            EnableHeadersVisualStyles = false,
            ColumnHeadersHeight = 34,
            RowTemplate = { Height = 29 }
        };

        grid.ColumnHeadersDefaultCellStyle.BackColor = palette.TileBg;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = palette.TextPrimary;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = palette.TileBg;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 8.5f);
        grid.DefaultCellStyle.BackColor = palette.CardBg;
        grid.DefaultCellStyle.ForeColor = palette.TextPrimary;
        grid.DefaultCellStyle.SelectionBackColor = palette.Primary;
        grid.DefaultCellStyle.SelectionForeColor = Color.White;
        grid.AlternatingRowsDefaultCellStyle.BackColor = palette.TileBg;

        AddColumn(grid, "Disk", "Đĩa", 48);
        AddColumn(grid, "Model", "Model ổ đĩa", 150);
        AddColumn(grid, "Bus", "Bus", 65);
        AddColumn(grid, "Serial", "Serial", 130);
        AddColumn(grid, "Style", "Kiểu phân vùng", 95);
        AddColumn(grid, "DiskSize", "Dung lượng đĩa", 95);
        AddColumn(grid, "DiskStatus", "Trạng thái đĩa", 110);
        AddColumn(grid, "LogicalSector", "Sector logic", 85);
        AddColumn(grid, "PhysicalSector", "Sector vật lý", 85);
        AddColumn(grid, "Partition", "Phân vùng", 72);
        AddColumn(grid, "Drive", "Ổ", 45);
        AddColumn(grid, "Label", "Nhãn", 105);
        AddColumn(grid, "FileSystem", "Hệ thống tệp", 85);
        AddColumn(grid, "Type", "Loại phân vùng", 100);
        AddColumn(grid, "Status", "Trạng thái", 90);
        AddColumn(grid, "VolumeHealth", "Sức khỏe volume", 105);
        AddColumn(grid, "VolumeStatus", "Trạng thái volume", 110);
        AddColumn(grid, "Size", "Dung lượng", 90);
        AddColumn(grid, "Used", "Đã dùng", 90);
        AddColumn(grid, "Free", "Còn trống", 90);
        AddColumn(grid, "UsedPercent", "% sử dụng", 78);
        AddColumn(grid, "Offset", "Offset", 90);
        AddColumn(grid, "AllocationUnit", "Allocation unit", 95);
        AddColumn(grid, "LargestFreeExtent", "Vùng trống lớn nhất", 115);
        AddColumn(grid, "Boot", "Boot", 48);
        AddColumn(grid, "System", "System", 55);
        AddColumn(grid, "Hidden", "Ẩn", 45);
        AddColumn(grid, "ReadOnly", "Chỉ đọc", 70);
        AddColumn(grid, "AccessPaths", "Đường dẫn truy cập", 160);
        return grid;
    }

    private static void AddColumn(DataGridView grid, string name, string header, int minimumWidth)
    {
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = name,
            HeaderText = header,
            MinimumWidth = minimumWidth,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });
    }

    private async Task LoadInventoryAsync()
    {
        _refreshButton.Enabled = false;
        _statusLabel.Text = "Đang đọc thông tin ổ đĩa và phân vùng...";
        try
        {
            var result = await DiskInventoryService.GetInventoryAsync();
            _disks = result.Disks;
            PopulateGrid();
            PopulateSummary();
            PopulateDiskMaps();
            int partitionCount = _disks.Sum(disk => disk.Partitions.Count);
            _statusLabel.Text = $"Đã tải {_disks.Count} ổ đĩa và {partitionCount} phân vùng. Dữ liệu chỉ đọc.";
        }

        catch (Exception ex)
        {
            _statusLabel.Text = "Không thể tải thông tin ổ đĩa.";
            MessageBox.Show(
                this,
                $"Không thể đọc thông tin ổ đĩa.\n\n{ex.Message}",
                "Lỗi đọc thông tin ổ đĩa",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            if (!IsDisposed)
                _refreshButton.Enabled = true;
        }
    }

    private async Task RunPartitionWizardActionAsync(ToolActionButton action, ToolStripMenuItem menuItem)
    {
        menuItem.Enabled = false;
        SetStatus($"Đang mở MiniTool: {action.Label}...");
        try
        {
            await action.Handler(SetStatus);
            SetStatus($"Đã xử lý yêu cầu: {action.Label}.");
        }
        catch (Exception ex)
        {
            SetStatus($"Không thể mở MiniTool: {action.Label}.");
            MessageBox.Show(
                this,
                $"Không thể mở MiniTool cho chức năng {action.Label}.\n\n{ex.Message}",
                "Lỗi MiniTool",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            menuItem.Enabled = true;
        }
    }

    private void SetStatus(string message)
    {
        if (IsDisposed || !IsHandleCreated)
            return;

        if (InvokeRequired)
        {
            BeginInvoke(() => SetStatus(message));
            return;
        }

        _statusLabel.Text = message;
    }

    private void PopulateSummary()
    {
        _statValues["Disks"].Text = _disks.Count.ToString();
        _statValues["Partitions"].Text = _disks.Sum(disk => disk.Partitions.Count).ToString();
        _statValues["Capacity"].Text = FormatBytes(_disks.Sum(disk => disk.SizeBytes));
        long freeBytes = _disks
            .SelectMany(disk => disk.Partitions)
            .Where(partition => partition.FreeBytes.HasValue)
            .Sum(partition => partition.FreeBytes!.Value);
        _statValues["Free"].Text = FormatBytes(freeBytes);
    }

    private void PopulateGrid()
    {
        _partitionGrid.Rows.Clear();
        foreach (var disk in _disks)
        {
            if (disk.Partitions.Count == 0)
            {
                AddPartitionRow(disk, null);
                continue;
            }

            foreach (var partition in disk.Partitions.OrderBy(partition => partition.PartitionNumber))
                AddPartitionRow(disk, partition);
        }
    }

    private void AddPartitionRow(DiskInventory disk, DiskPartitionInventory? partition)
    {
        int rowIndex = _partitionGrid.Rows.Add(
            $"Disk {disk.Number}",
            disk.Name,
            disk.BusType,
            disk.SerialNumber,
            disk.PartitionStyle,
            FormatBytes(disk.SizeBytes),
            $"{disk.HealthStatus} / {disk.OperationalStatus} / Boot:{YesNo(disk.IsBoot)} / System:{YesNo(disk.IsSystem)} / Offline:{YesNo(disk.IsOffline)} / Read-only:{YesNo(disk.IsReadOnly)}",
            FormatBytes(disk.LogicalSectorSize),
            FormatBytes(disk.PhysicalSectorSize),
            partition?.PartitionNumber.ToString() ?? "",
            partition is null || string.IsNullOrWhiteSpace(partition.DriveLetter) ? "" : $"{partition.DriveLetter}:",
            partition?.Label ?? "",
            partition?.FileSystem ?? "",
            partition?.PartitionType ?? "",
            partition?.Status ?? "",
            partition?.VolumeHealth ?? "",
            partition?.VolumeStatus ?? "",
            partition is null ? "" : FormatBytes(partition.SizeBytes),
            partition?.UsedBytes is long used ? FormatBytes(used) : "",
            partition?.FreeBytes is long free ? FormatBytes(free) : "",
            partition?.UsedPercent is double usedPercent ? $"{usedPercent:F1}%" : "",
            partition is null ? "" : FormatBytes(partition.OffsetBytes),
            partition is null ? "" : FormatBytes(partition.AllocationUnitSize),
            FormatBytes(disk.LargestFreeExtentBytes),
            YesNo(partition?.IsBoot ?? false),
            YesNo(partition?.IsSystem ?? false),
            YesNo(partition?.IsHidden ?? false),
            YesNo(partition?.IsReadOnly ?? false),
            partition?.AccessPaths ?? "");

        _partitionGrid.Rows[rowIndex].Tag = partition;
    }

    private void PopulateDiskMaps()
    {
        _mapRows.Clear();
        _mapViewport.Controls.Clear();
        int top = _mapViewport.Padding.Top;
        foreach (var disk in _disks)
        {
            var row = new DiskMapRow(disk, _palette)
            {
                Location = new Point(_mapViewport.Padding.Left, top),
                Width = Math.Max(200, _mapViewport.ClientSize.Width - _mapViewport.Padding.Horizontal - 8),
                Height = 100
            };
            row.PartitionClicked += SelectPartition;
            _mapRows.Add(row);
            _mapViewport.Controls.Add(row);
            top += row.Height + 8;
        }

        _mapViewport.AutoScrollMinSize = new Size(0, top + _mapViewport.Padding.Bottom);
    }

    private void LayoutDiskMaps()
    {
        int width = Math.Max(200, _mapViewport.ClientSize.Width - _mapViewport.Padding.Horizontal - 8);
        int top = _mapViewport.Padding.Top;
        foreach (var row in _mapRows)
        {
            row.SetBounds(_mapViewport.Padding.Left, top, width, row.Height);
            top += row.Height + 8;
        }

        _mapViewport.AutoScrollMinSize = new Size(0, top + _mapViewport.Padding.Bottom);
    }

    private void SelectPartition(DiskPartitionInventory partition)
    {
        foreach (DataGridViewRow row in _partitionGrid.Rows)
        {
            if (!ReferenceEquals(row.Tag, partition))
                continue;

            _partitionGrid.ClearSelection();
            row.Selected = true;
            if (row.Cells.Count > 0)
                _partitionGrid.CurrentCell = row.Cells[0];
            break;
        }
    }

    private static string YesNo(bool value) => value ? "Có" : "Không";

    private static string FormatBytes(long bytes)
    {
        if (bytes < 0)
            return "—";
        if (bytes >= 1024L * 1024 * 1024)
            return $"{bytes / (1024d * 1024 * 1024):N2} GB";
        if (bytes >= 1024L * 1024)
            return $"{bytes / (1024d * 1024):N1} MB";
        if (bytes >= 1024)
            return $"{bytes / 1024d:N1} KB";
        return $"{bytes:N0} B";
    }

    private sealed class DiskMapRow : Control
    {
        private readonly DiskInventory _disk;
        private readonly AdminLtePalette _palette;
        private readonly List<(DiskPartitionInventory Partition, Rectangle Bounds)> _partitionBounds = [];

        public event Action<DiskPartitionInventory>? PartitionClicked;

        public DiskMapRow(DiskInventory disk, AdminLtePalette palette)
        {
            _disk = disk;
            _palette = palette;
            BackColor = palette.CardBg;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.Grouping;
            AccessibleName = $"Disk {disk.Number}: {disk.Name}";
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            foreach (var (partition, bounds) in _partitionBounds)
            {
                if (bounds.Contains(e.Location))
                {
                    PartitionClicked?.Invoke(partition);
                    return;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var graphics = e.Graphics;
            graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            graphics.Clear(_palette.CardBg);

            using var headerFont = new Font("Segoe UI Semibold", 8.5f);
            string header = $"Disk {_disk.Number}  |  {_disk.Name}  |  {FormatBytes(_disk.SizeBytes)}  |  {_disk.PartitionStyle}  |  {_disk.BusType}  |  {_disk.HealthStatus}  |  Boot:{YesNo(_disk.IsBoot)}  System:{YesNo(_disk.IsSystem)}";
            TextRenderer.DrawText(
                graphics,
                header,
                headerFont,
                new Rectangle(12, 7, Width - 24, 21),
                _palette.TextPrimary,
                TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            _partitionBounds.Clear();
            var partitions = _disk.Partitions.OrderBy(partition => partition.OffsetBytes).ToList();
            if (partitions.Count == 0)
                return;

            const int left = 12;
            const int right = 12;
            const int top = 33;
            const int barHeight = 55;
            int availableWidth = Math.Max(1, Width - left - right);
            var widths = CalculateWidths(partitions, availableWidth, _disk.SizeBytes);
            int x = left;

            using var borderPen = new Pen(_palette.CardBorder);
            using var usedTextFont = new Font("Segoe UI Semibold", 7.5f);
            for (int i = 0; i < partitions.Count; i++)
            {
                var partition = partitions[i];
                int segmentWidth = widths[i];
                if (segmentWidth <= 0)
                    continue;

                var bounds = new Rectangle(x, top, segmentWidth, barHeight);
                _partitionBounds.Add((partition, bounds));
                using var freeBrush = new SolidBrush(_palette.TileBg);
                graphics.FillRectangle(freeBrush, bounds);

                Color usedColor = GetPartitionColor(partition);
                int innerWidth = Math.Max(0, bounds.Width - 2);
                int usedWidth = partition.UsedPercent is double percent
                    ? (int)Math.Round(innerWidth * percent / 100)
                    : innerWidth;
                if (usedWidth > 0)
                {
                    using var usedBrush = new SolidBrush(usedColor);
                    graphics.FillRectangle(usedBrush, bounds.X + 1, bounds.Y + 1, usedWidth, bounds.Height - 2);
                }

                graphics.DrawRectangle(borderPen, bounds);
                if (bounds.Width >= 74)
                {
                    string volumeName = string.IsNullOrWhiteSpace(partition.DriveLetter)
                        ? (string.IsNullOrWhiteSpace(partition.Label) ? partition.PartitionType : partition.Label)
                        : $"{partition.DriveLetter}: {partition.Label}".TrimEnd();
                    string detail = $"{volumeName}  {FormatBytes(partition.SizeBytes)}";
                    TextRenderer.DrawText(
                        graphics,
                        detail,
                        usedTextFont,
                        Rectangle.Inflate(bounds, -4, -2),
                        Color.White,
                        TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                }

                x += segmentWidth;
            }
        }

        private static int[] CalculateWidths(
            IReadOnlyList<DiskPartitionInventory> partitions,
            int availableWidth,
            long diskSize)
        {
            int count = partitions.Count;
            if (count == 0)
                return [];

            int minimum = Math.Max(1, Math.Min(48, availableWidth / count));
            var rawWidths = partitions
                .Select(partition => diskSize > 0
                    ? availableWidth * (double)partition.SizeBytes / diskSize
                    : (double)availableWidth / count)
                .ToArray();
            var smallIndexes = Enumerable.Range(0, count)
                .Where(index => rawWidths[index] < minimum)
                .ToHashSet();

            if (smallIndexes.Count * minimum >= availableWidth)
                return Enumerable.Repeat(availableWidth / count, count).Select(width => Math.Max(1, width)).ToArray();

            var widths = new int[count];
            foreach (int index in smallIndexes)
                widths[index] = minimum;

            int remainingWidth = availableWidth - smallIndexes.Count * minimum;
            double remainingSize = Enumerable.Range(0, count)
                .Where(index => !smallIndexes.Contains(index))
                .Sum(index => (double)Math.Max(0, partitions[index].SizeBytes));
            int usedWidth = smallIndexes.Count * minimum;
            for (int index = 0; index < count; index++)
            {
                if (smallIndexes.Contains(index))
                    continue;

                widths[index] = remainingSize > 0
                    ? (int)Math.Floor(remainingWidth * Math.Max(0, partitions[index].SizeBytes) / remainingSize)
                    : remainingWidth / Math.Max(1, count - smallIndexes.Count);
                usedWidth += widths[index];
            }

            widths[^1] += availableWidth - usedWidth;
            return widths;
        }

        private Color GetPartitionColor(DiskPartitionInventory partition)
        {
            if (partition.IsSystem)
                return _palette.Info;
            if (partition.PartitionType.Contains("Recovery", StringComparison.OrdinalIgnoreCase))
                return _palette.Danger;
            if (partition.IsHidden)
                return _palette.Warning;
            return _palette.Primary;
        }
    }
}
