using System.Drawing.Text;
using TienIchCaiWinAdminLTE.Theme;

namespace TienIchCaiWinAdminLTE.Views;

public sealed class WindowsSettingsView : Panel
{
    private readonly AdminLtePalette _palette;
    private readonly Panel _itemsPanel;
    private readonly Label _statusLabel;
    private readonly TextBox _logBox;
    private readonly List<(Control Control, int Height)> _layoutItems = [];

    public WindowsSettingsView(AdminLtePalette palette, IReadOnlyList<ToolActionButton> actions)
    {
        _palette = palette;
        Dock = DockStyle.Fill;
        BackColor = palette.ContentBg;
        Padding = new Padding(0, 4, 0, 8);

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 76,
            BackColor = palette.CardBg,
            Padding = new Padding(16, 10, 16, 8)
        };

        var title = new Label
        {
            Dock = DockStyle.Top,
            Height = 27,
            Text = "Thiết lập Windows",
            Font = new Font("Segoe UI Semibold", 11f),
            ForeColor = palette.TextPrimary
        };

        var description = new Label
        {
            Dock = DockStyle.Top,
            Height = 26,
            Text = "Chọn một mục để mở trang cài đặt tương ứng hoặc chạy thao tác hệ thống.",
            Font = new Font("Segoe UI", 9f),
            ForeColor = palette.TextSecondary
        };
        header.Controls.Add(description);
        header.Controls.Add(title);

        var logPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 148,
            BackColor = palette.CardBg,
            Padding = new Padding(12, 8, 12, 10)
        };

        _statusLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 25,
            Text = "Sẵn sàng. Chọn một mục bên trên.",
            Font = new Font("Segoe UI Semibold", 9f),
            ForeColor = palette.TextSecondary
        };

        _logBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = palette.IsDark ? Color.FromArgb(20, 23, 27) : Color.FromArgb(248, 249, 250),
            ForeColor = palette.TextPrimary,
            Font = new Font("Consolas", 9f)
        };
        logPanel.Controls.Add(_logBox);
        logPanel.Controls.Add(_statusLabel);

        _itemsPanel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = palette.ContentBg,
            Padding = new Padding(12, 10, 12, 10)
        };
        _itemsPanel.Resize += (_, _) => LayoutItems();

        string? currentGroup = null;
        foreach (var action in actions)
        {
            if (!string.Equals(currentGroup, action.Group, StringComparison.Ordinal))
            {
                currentGroup = action.Group;
                AddGroupHeader(currentGroup);
            }

            var row = new SettingRow(action, palette);
            row.Click += async (_, _) => await RunActionAsync(action, row);
            AddLayoutItem(row, 72);
        }

        Controls.Add(_itemsPanel);
        Controls.Add(logPanel);
        Controls.Add(header);
        LayoutItems();
    }

    private void AddGroupHeader(string text)
    {
        var label = new Label
        {
            Text = text,
            Height = 32,
            Padding = new Padding(2, 8, 0, 0),
            Font = new Font("Segoe UI Semibold", 10f),
            ForeColor = _palette.TextSecondary
        };
        AddLayoutItem(label, 36);
    }

    private void AddLayoutItem(Control control, int height)
    {
        _itemsPanel.Controls.Add(control);
        _layoutItems.Add((control, height));
    }

    private void LayoutItems()
    {
        int width = Math.Max(180, _itemsPanel.ClientSize.Width - _itemsPanel.Padding.Horizontal - 8);
        int top = _itemsPanel.Padding.Top;
        foreach (var (control, height) in _layoutItems)
        {
            control.SetBounds(_itemsPanel.Padding.Left, top, width, height);
            top += height;
            if (control is SettingRow)
                top += 6;
        }

        _itemsPanel.AutoScrollMinSize = new Size(0, top + _itemsPanel.Padding.Bottom);
    }

    private async Task RunActionAsync(ToolActionButton action, SettingRow row)
    {
        row.Enabled = false;
        _logBox.Clear();
        _statusLabel.Text = $"Đang thực hiện: {action.Label}...";
        AppendLog($">>> {action.Label}");
        try
        {
            await action.Handler(AppendLog);
            _statusLabel.Text = $"Hoàn tất: {action.Label}";
        }
        catch (Exception ex)
        {
            AppendLog($"[LỖI] {ex.Message}");
            _statusLabel.Text = "Có lỗi xảy ra. Xem chi tiết bên dưới.";
        }
        finally
        {
            row.Enabled = true;
        }
    }

    private void AppendLog(string line)
    {
        if (IsDisposed || !IsHandleCreated)
            return;

        if (InvokeRequired)
        {
            BeginInvoke(() => AppendLog(line));
            return;
        }

        _logBox.AppendText(line + Environment.NewLine);
    }

    private sealed class SettingRow : Control
    {
        private readonly ToolActionButton _action;
        private readonly AdminLtePalette _palette;
        private bool _isHovered;

        public SettingRow(ToolActionButton action, AdminLtePalette palette)
        {
            _action = action;
            _palette = palette;
            Height = 72;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = action.Label;
            AccessibleDescription = action.Description;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _isHovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _isHovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode is Keys.Enter or Keys.Space)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }

            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var graphics = e.Graphics;
            graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var bounds = ClientRectangle;
            bounds.Width -= 1;
            bounds.Height -= 1;
            using var background = new SolidBrush(_isHovered ? _palette.TileHoverBg : _palette.TileBg);
            using var border = new Pen(_palette.CardBorder);
            graphics.FillRectangle(background, bounds);
            graphics.DrawRectangle(border, bounds);

            var iconBounds = new Rectangle(14, (Height - 40) / 2, 40, 40);
            using var iconBackground = new SolidBrush(Color.FromArgb(35, _action.AccentColor));
            using var iconFont = new Font("Segoe MDL2 Assets", 17f);
            graphics.FillRectangle(iconBackground, iconBounds);
            TextRenderer.DrawText(
                graphics,
                _action.Glyph,
                iconFont,
                iconBounds,
                _action.AccentColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            int textLeft = iconBounds.Right + 14;
            int textWidth = Math.Max(40, Width - textLeft - 52);
            using var titleFont = new Font("Segoe UI Semibold", 9.5f);
            using var descriptionFont = new Font("Segoe UI", 8.5f);
            using var titleBrush = new SolidBrush(_palette.TextPrimary);
            using var descriptionBrush = new SolidBrush(_palette.TextSecondary);
            graphics.DrawString(_action.Label, titleFont, titleBrush, new RectangleF(textLeft, 15, textWidth, 20));
            graphics.DrawString(_action.Description, descriptionFont, descriptionBrush, new RectangleF(textLeft, 37, textWidth, 20));

            using var arrowFont = new Font("Segoe UI", 17f);
            TextRenderer.DrawText(
                graphics,
                "›",
                arrowFont,
                new Rectangle(Width - 38, 21, 20, 28),
                _palette.TextSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}
