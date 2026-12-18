using System.Drawing.Drawing2D;
using System.Drawing.Text;
using TienIchCaiWinAdminLTE.Models;
using TienIchCaiWinAdminLTE.Theme;

namespace TienIchCaiWinAdminLTE.Controls;

public static class GraphicsHelper
{
    public static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        if (radius <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        int d = radius * 2;
        var arc = new Rectangle(bounds.Location, new Size(d, d));

        path.AddArc(arc, 180, 90);
        arc.X = bounds.Right - d;
        path.AddArc(arc, 270, 90);
        arc.Y = bounds.Bottom - d;
        path.AddArc(arc, 0, 90);
        arc.X = bounds.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static GraphicsPath CreateTopRoundedRect(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        int d = radius * 2;
        var arc = new Rectangle(bounds.Location, new Size(d, d));

        path.AddArc(arc, 180, 90);
        arc.X = bounds.Right - d;
        path.AddArc(arc, 270, 90);
        path.AddLine(bounds.Right, bounds.Bottom, bounds.Left, bounds.Bottom);
        path.CloseFigure();
        return path;
    }
}

public sealed class SidebarNavButton : Control
{
    private bool _isHovered;
    private bool _isActive;
    private bool _isCollapsed;
    private AdminLtePalette _palette = AdminLteTheme.Dark;

    public string Glyph { get; set; } = "\uE80F";
    public string NavTitle { get; set; } = string.Empty;
    public string BadgeText { get; set; } = string.Empty;
    public ToolCategory Category { get; set; }

    public bool IsActive
    {
        get => _isActive;
        set { _isActive = value; Invalidate(); }
    }

    public bool IsCollapsed
    {
        get => _isCollapsed;
        set { _isCollapsed = value; Invalidate(); }
    }

    public SidebarNavButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Height = 42;
        Cursor = Cursors.Hand;
        Margin = new Padding(10, 3, 10, 3);
    }

    public void ApplyTheme(AdminLtePalette palette)
    {
        _palette = palette;
        Invalidate();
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

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = GraphicsHelper.CreateRoundedRect(rect, 6);

        if (_isActive)
        {
            using var bg = new SolidBrush(_palette.SidebarActiveBg);
            g.FillPath(bg, path);
        }
        else if (_isHovered)
        {
            using var bg = new SolidBrush(_palette.SidebarHoverBg);
            g.FillPath(bg, path);
        }

        var textColor = _isActive ? Color.White : _palette.SidebarText;

        using var iconFont = new Font("Segoe MDL2 Assets", 12f, FontStyle.Regular);
        var iconRect = _isCollapsed
            ? new Rectangle(0, 0, Width, Height)
            : new Rectangle(12, 0, 24, Height);

        TextRenderer.DrawText(
            g,
            Glyph,
            iconFont,
            iconRect,
            textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding
        );

        if (_isCollapsed)
        {
            return;
        }

        using var textFont = new Font("Segoe UI", 9.5f, _isActive ? FontStyle.Bold : FontStyle.Regular);
        int badgeWidth = string.IsNullOrEmpty(BadgeText) ? 0 : 34;
        var textRect = new Rectangle(42, 0, Width - 48 - badgeWidth, Height);

        TextRenderer.DrawText(
            g,
            NavTitle,
            textFont,
            textRect,
            textColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix
        );

        if (!string.IsNullOrEmpty(BadgeText))
        {
            var badgeRect = new Rectangle(Width - 36, (Height - 20) / 2, 26, 20);
            using var badgePath = GraphicsHelper.CreateRoundedRect(badgeRect, 10);
            var badgeBgColor = _isActive
                ? Color.FromArgb(45, 255, 255, 255)
                : Color.FromArgb(65, 255, 255, 255);
            using var badgeBrush = new SolidBrush(badgeBgColor);
            g.FillPath(badgeBrush, badgePath);

            using var badgeFont = new Font("Segoe UI", 8f, FontStyle.Bold);
            TextRenderer.DrawText(
                g,
                BadgeText,
                badgeFont,
                badgeRect,
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix
            );
        }
    }
}

public sealed class AdminTileButton : Control
{
    private bool _isHovered;
    private bool _isPressed;
    private AdminLtePalette _palette = AdminLteTheme.Dark;

    public ToolItem Item { get; }

    public AdminTileButton(ToolItem item)
    {
        Item = item;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        Height = 66;
        MinimumSize = new Size(210, 66);
        Margin = new Padding(6);
    }

    public void ApplyTheme(AdminLtePalette palette)
    {
        _palette = palette;
        Invalidate();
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
        _isPressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _isPressed = true;
            Invalidate();
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _isPressed = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = GraphicsHelper.CreateRoundedRect(rect, 8);

        var bgColor = _isHovered ? _palette.TileHoverBg : _palette.TileBg;
        if (_isPressed)
        {
            bgColor = ControlPaint.Dark(bgColor, 0.04f);
        }

        using (var bgBrush = new SolidBrush(bgColor))
        {
            g.FillPath(bgBrush, path);
        }

        var borderColor = _isHovered ? Item.AccentColor : _palette.TileBorder;
        using (var borderPen = new Pen(borderColor, _isHovered ? 1.4f : 1f))
        {
            g.DrawPath(borderPen, path);
        }

        // Left icon badge
        var badgeRect = new Rectangle(12, (Height - 38) / 2, 38, 38);
        using (var badgePath = GraphicsHelper.CreateRoundedRect(badgeRect, 8))
        {
            var softTint = Color.FromArgb(_palette.IsDark ? 42 : 28, Item.AccentColor);
            using var badgeBrush = new SolidBrush(softTint);
            g.FillPath(badgeBrush, badgePath);
        }

        using (var iconFont = new Font("Segoe MDL2 Assets", 14f, FontStyle.Regular))
        {
            TextRenderer.DrawText(
                g,
                Item.Glyph,
                iconFont,
                badgeRect,
                Item.AccentColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding
            );
        }

        // Title & subtitle (NoPrefix disables '&' mnemonic underlines)
        int textX = badgeRect.Right + 12;
        int textW = Math.Max(40, Width - textX - 12);

        using var titleFont = new Font("Segoe UI Semibold", 9.5f, FontStyle.Regular);
        var titleRect = new Rectangle(textX, 12, textW, 22);
        TextRenderer.DrawText(
            g,
            Item.Title,
            titleFont,
            titleRect,
            _palette.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix
        );

        using var subFont = new Font("Segoe UI", 8f, FontStyle.Regular);
        var subRect = new Rectangle(textX, 34, textW, 18);
        TextRenderer.DrawText(
            g,
            Item.Subtitle,
            subFont,
            subRect,
            _palette.TextSecondary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix
        );
    }
}

public sealed class AdminCardPanel : Panel
{
    private AdminLtePalette _palette = AdminLteTheme.Dark;
    private readonly TableLayoutPanel _grid;
    private readonly List<AdminTileButton> _tiles = new();

    public ToolGroupInfo GroupInfo { get; }

    public AdminCardPanel(ToolGroupInfo groupInfo)
    {
        GroupInfo = groupInfo;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Padding = new Padding(12, 48, 12, 12);
        Margin = new Padding(0, 0, 0, 16);

        _grid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        for (int i = 0; i < 3; i++)
        {
            _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3333f));
        }

        Controls.Add(_grid);
    }

    public void SetTiles(IEnumerable<AdminTileButton> tiles)
    {
        _grid.SuspendLayout();
        _grid.Controls.Clear();
        _grid.RowStyles.Clear();
        _tiles.Clear();

        var list = tiles.ToList();
        _tiles.AddRange(list);

        int cols = _grid.ColumnCount;
        int rows = Math.Max(1, (int)Math.Ceiling(list.Count / (double)cols));
        _grid.RowCount = rows;
        for (int r = 0; r < rows; r++)
        {
            _grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        for (int i = 0; i < list.Count; i++)
        {
            var tile = list[i];
            tile.Dock = DockStyle.Fill;
            tile.ApplyTheme(_palette);
            _grid.Controls.Add(tile, i % cols, i / cols);
        }

        _grid.ResumeLayout(true);
        UpdateCardHeight();
        Invalidate();
    }

    public void UpdateColumns(int availableWidth)
    {
        int desiredCols = availableWidth >= 760 ? 3 : (availableWidth >= 500 ? 2 : 1);
        if (_grid.ColumnCount == desiredCols && _tiles.Count > 0)
        {
            UpdateCardHeight();
            return;
        }

        _grid.SuspendLayout();
        _grid.Controls.Clear();
        _grid.ColumnStyles.Clear();
        _grid.RowStyles.Clear();
        _grid.ColumnCount = desiredCols;

        float pct = 100f / desiredCols;
        for (int c = 0; c < desiredCols; c++)
        {
            _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, pct));
        }

        int rows = Math.Max(1, (int)Math.Ceiling(_tiles.Count / (double)desiredCols));
        _grid.RowCount = rows;
        for (int r = 0; r < rows; r++)
        {
            _grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        for (int i = 0; i < _tiles.Count; i++)
        {
            _grid.Controls.Add(_tiles[i], i % desiredCols, i / desiredCols);
        }

        _grid.ResumeLayout(true);
        UpdateCardHeight();
    }

    private void UpdateCardHeight()
    {
        int gridHeight = _grid.GetPreferredSize(new Size(Math.Max(200, Width - Padding.Horizontal), 0)).Height;
        Height = Padding.Top + gridHeight + Padding.Bottom;
    }

    public void ApplyTheme(AdminLtePalette palette)
    {
        _palette = palette;
        BackColor = palette.ContentBg;
        foreach (var tile in _tiles)
        {
            tile.ApplyTheme(palette);
        }
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var cardPath = GraphicsHelper.CreateRoundedRect(rect, 8);

        using (var bgBrush = new SolidBrush(_palette.CardBg))
        {
            g.FillPath(bgBrush, cardPath);
        }

        // AdminLTE card-outline top 3px accent bar
        var topRect = new Rectangle(0, 0, Width - 1, 8);
        using (var topClip = GraphicsHelper.CreateTopRoundedRect(topRect, 8))
        {
            g.SetClip(topClip);
            using var accentBrush = new SolidBrush(GroupInfo.AccentColor);
            g.FillRectangle(accentBrush, 0, 0, Width, 3);
            g.ResetClip();
        }

        using (var borderPen = new Pen(_palette.CardBorder, 1f))
        {
            g.DrawPath(borderPen, cardPath);
        }

        // Header divider
        using (var divPen = new Pen(_palette.CardBorder, 1f))
        {
            g.DrawLine(divPen, 14, 42, Width - 14, 42);
        }

        // Header icon
        using (var iconFont = new Font("Segoe MDL2 Assets", 11.5f, FontStyle.Regular))
        {
            TextRenderer.DrawText(
                g,
                GroupInfo.Glyph,
                iconFont,
                new Rectangle(14, 8, 24, 30),
                GroupInfo.AccentColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding
            );
        }

        // Header title
        using (var titleFont = new Font("Segoe UI", 10.5f, FontStyle.Bold))
        {
            TextRenderer.DrawText(
                g,
                GroupInfo.Title,
                titleFont,
                new Rectangle(42, 8, Width - 130, 30),
                _palette.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix
            );
        }

        // Right count badge
        string countText = $"{_tiles.Count} công cụ";
        var badgeRect = new Rectangle(Width - 92, 13, 76, 22);
        using (var badgePath = GraphicsHelper.CreateRoundedRect(badgeRect, 11))
        {
            using var badgeBg = new SolidBrush(Color.FromArgb(30, GroupInfo.AccentColor));
            g.FillPath(badgeBg, badgePath);
        }
        using (var badgeFont = new Font("Segoe UI Semibold", 8f, FontStyle.Regular))
        {
            TextRenderer.DrawText(
                g,
                countText,
                badgeFont,
                badgeRect,
                GroupInfo.AccentColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix
            );
        }
    }
}

public sealed class AdminCalloutBar : Control
{
    private AdminLtePalette _palette = AdminLteTheme.Dark;
    public string Message { get; set; } = string.Empty;

    public AdminCalloutBar()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Height = 40;
        Margin = new Padding(0, 0, 0, 14);
    }

    public void ApplyTheme(AdminLtePalette palette)
    {
        _palette = palette;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = GraphicsHelper.CreateRoundedRect(rect, 6);

        using (var bg = new SolidBrush(_palette.NoticeBg))
        {
            g.FillPath(bg, path);
        }

        using (var border = new Pen(Color.FromArgb(90, _palette.NoticeBorder), 1f))
        {
            g.DrawPath(border, path);
        }

        // Left 4px callout stripe
        g.SetClip(path);
        using (var stripe = new SolidBrush(_palette.NoticeBorder))
        {
            g.FillRectangle(stripe, 0, 0, 4, Height);
        }
        g.ResetClip();

        using var iconFont = new Font("Segoe MDL2 Assets", 11f, FontStyle.Regular);
        TextRenderer.DrawText(
            g,
            "\uE946",
            iconFont,
            new Rectangle(12, 0, 22, Height),
            _palette.NoticeBorder,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding
        );

        using var textFont = new Font("Segoe UI Semibold", 9f, FontStyle.Regular);
        TextRenderer.DrawText(
            g,
            Message,
            textFont,
            new Rectangle(38, 0, Width - 48, Height),
            _palette.NoticeText,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix
        );
    }
}
