using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using TienIchCaiWinAdminLTE.Controls;
using TienIchCaiWinAdminLTE.Data;
using TienIchCaiWinAdminLTE.Models;
using TienIchCaiWinAdminLTE.Services;
using TienIchCaiWinAdminLTE.Theme;
using TienIchCaiWinAdminLTE.Views;

namespace TienIchCaiWinAdminLTE;

public sealed class MainForm : Form
{
    private const int SidebarExpandedWidth = 232;
    private const int SidebarCollapsedWidth = 64;

    private bool _isDark = true;
    private bool _isSidebarCollapsed;
    private ToolCategory _activeCategory = ToolCategory.All;
    private ToolItem? _activeToolItem;
    private AdminLtePalette _palette = AdminLteTheme.Dark;

    // Layout containers
    private readonly Panel _sidebar;
    private readonly Panel _sidebarHeader;
    private readonly FlowLayoutPanel _sidebarNavList;
    private readonly Label _sidebarFooterLabel;

    private readonly Panel _mainContainer;
    private readonly Panel _navbar;
    private readonly Panel _contentScroll;
    private readonly Panel _contentStack;
    private readonly Panel _footer;

    // Navbar controls
    private readonly Button _btnMenuToggle;
    private readonly Label _lblBreadcrumb;
    private readonly Panel _searchBoxWrap;
    private readonly TextBox _txtSearch;
    private readonly Button _btnThemeToggle;
    private readonly Button _btnSettings;
    private readonly Button _btnMin;
    private readonly Button _btnMax;
    private readonly Button _btnClose;

    // Content controls
    private Panel? _subViewContainer;
    private readonly AdminCalloutBar _calloutBar;
    private readonly List<SidebarNavButton> _navButtons = new();
    private readonly List<AdminCardPanel> _cards = new();

    // Footer controls
    private readonly Label _lblFooterLeft;
    private readonly Label _lblFooterRight;

    public MainForm()
    {
        var settings = AppSettingsService.Load();
        _isDark = settings.IsDark;
        _isSidebarCollapsed = settings.IsSidebarCollapsed;
        _activeCategory = Enum.IsDefined(typeof(ToolCategory), settings.ActiveCategory)
            ? (ToolCategory)settings.ActiveCategory
            : ToolCategory.All;
        _palette = _isDark ? AdminLteTheme.Dark : AdminLteTheme.Light;

        Text = "Tiện ích hỗ trợ cài đặt Windows - Office v5.0.0.5";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(Math.Clamp(settings.WindowWidth, 820, 3840), Math.Clamp(settings.WindowHeight, 560, 2160));
        MinimumSize = new Size(820, 560);
        if (settings.IsWindowMaximized)
            WindowState = FormWindowState.Maximized;
        DoubleBuffered = true;
        Font = new Font("Segoe UI", 9.5f);
        FormClosing += (_, _) => SaveAppSettings();

        // 1. Sidebar
        _sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = SidebarExpandedWidth
        };

        _sidebarHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 54,
            Cursor = Cursors.SizeAll
        };
        _sidebarHeader.Paint += SidebarHeader_Paint;
        _sidebarHeader.MouseDown += DragWindow_MouseDown;

        _sidebarFooterLabel = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 34,
            Text = "AdminLTE UI • v5.0.0.5",
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 8f)
        };

        _sidebarNavList = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(0, 10, 0, 10)
        };

        _sidebar.Controls.Add(_sidebarNavList);
        _sidebar.Controls.Add(_sidebarFooterLabel);
        _sidebar.Controls.Add(_sidebarHeader);

        // 2. Main container (Navbar + Content + Footer)
        _mainContainer = new Panel
        {
            Dock = DockStyle.Fill
        };

        _navbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 54,
            Padding = new Padding(12, 0, 8, 0)
        };
        _navbar.MouseDown += DragWindow_MouseDown;

        _btnMenuToggle = CreateNavIconButton("\uE700", 38, 38);
        _btnMenuToggle.Location = new Point(10, 8);
        _btnMenuToggle.Click += (_, _) => ToggleSidebar();

        _lblBreadcrumb = new Label
        {
            AutoSize = false,
            Location = new Point(56, 0),
            Size = new Size(320, 54),
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI Semibold", 10.5f, FontStyle.Regular),
            Text = "Dashboard  /  Tất cả công cụ"
        };
        _lblBreadcrumb.MouseDown += DragWindow_MouseDown;

        // Right-aligned window & utility controls
        _btnClose = CreateNavIconButton("\uE8BB", 38, 38);
        _btnClose.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnClose.Click += (_, _) => Close();

        _btnMax = CreateNavIconButton("\uE922", 38, 38);
        _btnMax.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnMax.Click += (_, _) => ToggleMaximize();

        _btnMin = CreateNavIconButton("\uE921", 38, 38);
        _btnMin.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnMin.Click += (_, _) => WindowState = FormWindowState.Minimized;

        _btnThemeToggle = CreateNavIconButton("\uE708", 38, 38);
        _btnThemeToggle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnThemeToggle.Click += (_, _) => ToggleTheme();

        _btnSettings = CreateNavIconButton("\uE713", 38, 38);
        _btnSettings.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnSettings.Click += (_, _) => ShowSettingsMenu();

        // Search input
        _searchBoxWrap = new Panel
        {
            Size = new Size(230, 32),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Padding = new Padding(10, 6, 10, 5)
        };
        _searchBoxWrap.Paint += SearchBoxWrap_Paint;

        _txtSearch = new TextBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 9.5f),
            PlaceholderText = "Tìm nhanh công cụ...",
            Text = AppSettingsService.Load().SearchText
        };
        _txtSearch.TextChanged += (_, _) =>
        {
            if (_activeToolItem is not null && !string.IsNullOrWhiteSpace(_txtSearch.Text))
            {
                CloseToolView();
            }
            RebuildCards();
            SaveAppSettings();
        };
        _searchBoxWrap.Controls.Add(_txtSearch);

        _navbar.Controls.Add(_btnMenuToggle);
        _navbar.Controls.Add(_lblBreadcrumb);
        _navbar.Controls.Add(_searchBoxWrap);
        _navbar.Controls.Add(_btnThemeToggle);
        _navbar.Controls.Add(_btnSettings);
        _navbar.Controls.Add(_btnMin);
        _navbar.Controls.Add(_btnMax);
        _navbar.Controls.Add(_btnClose);
        _navbar.Resize += (_, _) => LayoutNavbarRightControls();

        // 3. Content area
        _contentScroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(20, 16, 20, 16)
        };

        _contentStack = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };

        _calloutBar = new AdminCalloutBar
        {
            Dock = DockStyle.Top,
            Message = "Hãy sử dụng phần mềm có bản quyền hợp pháp, giấy tờ đầy đủ."
        };

        _contentScroll.Controls.Add(_contentStack);
        _contentScroll.Resize += (_, _) => UpdateCardLayouts();

        // 4. Footer
        _footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 34,
            Padding = new Padding(16, 0, 16, 0)
        };

        _lblFooterLeft = new Label
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 8.5f),
            Text = "© Minh Hải — Tiện ích hỗ trợ cài đặt Windows - Office v5.0.0.5"
        };

        _lblFooterRight = new Label
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleRight,
            Font = new Font("Segoe UI", 8.5f),
            Text = "Hỗ trợ phần mềm miễn phí, mã nguồn mở & bản quyền hợp pháp."
        };

        _footer.Controls.Add(_lblFooterLeft);
        _footer.Controls.Add(_lblFooterRight);

        _mainContainer.Controls.Add(_contentScroll);
        _mainContainer.Controls.Add(_footer);
        _mainContainer.Controls.Add(_navbar);

        Controls.Add(_mainContainer);
        Controls.Add(_sidebar);

        BuildSidebarNavigation();
        RebuildCards();
        LayoutNavbarRightControls();
        if (_isSidebarCollapsed)
        {
            _sidebar.Width = SidebarCollapsedWidth;
            foreach (var nav in _navButtons)
            {
                nav.IsCollapsed = true;
                nav.Width = SidebarCollapsedWidth - 20;
            }
            _sidebarFooterLabel.Visible = false;
        }
        ApplyTheme();
    }

    private Button CreateNavIconButton(string glyph, int w, int h)
    {
        var btn = new Button
        {
            Size = new Size(w, h),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe MDL2 Assets", 10.5f, FontStyle.Regular),
            Text = glyph,
            Cursor = Cursors.Hand,
            TabStop = false
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }

    private void LayoutNavbarRightControls()
    {
        int right = _navbar.ClientSize.Width - 10;
        _btnClose.Location = new Point(right - _btnClose.Width, 8);
        right = _btnClose.Left - 2;
        _btnMax.Location = new Point(right - _btnMax.Width, 8);
        right = _btnMax.Left - 2;
        _btnMin.Location = new Point(right - _btnMin.Width, 8);
        right = _btnMin.Left - 2;
        _btnSettings.Location = new Point(right - _btnSettings.Width, 8);
        right = _btnSettings.Left - 8;
        _btnThemeToggle.Location = new Point(right - _btnThemeToggle.Width, 8);
        right = _btnThemeToggle.Left - 12;
        _searchBoxWrap.Location = new Point(Math.Max(260, right - _searchBoxWrap.Width), 11);
    }

    private void BuildSidebarNavigation()
    {
        _sidebarNavList.Controls.Clear();
        _navButtons.Clear();

        AddNavItem(ToolCategory.All, "Tất cả công cụ", "\uE80F", ToolCatalog.Items.Count.ToString());
        foreach (var group in ToolCatalog.Groups)
        {
            AddNavItem(group.Category, group.Title, group.Glyph, group.BadgeText);
        }

        UpdateNavActiveState();
    }

    private void AddNavItem(ToolCategory category, string title, string glyph, string badge)
    {
        var nav = new SidebarNavButton
        {
            Category = category,
            NavTitle = title,
            Glyph = glyph,
            BadgeText = badge,
            Width = SidebarExpandedWidth - 20
        };
        nav.Click += (_, _) =>
        {
            _activeCategory = category;
            CloseToolView();
            UpdateNavActiveState();
            _lblBreadcrumb.Text = $"Dashboard  /  {title}";
            RebuildCards();
            SaveAppSettings();
        };

        _navButtons.Add(nav);
        _sidebarNavList.Controls.Add(nav);
    }

    private void UpdateNavActiveState()
    {
        foreach (var nav in _navButtons)
        {
            nav.IsActive = nav.Category == _activeCategory;
        }
    }

    private void RebuildCards()
    {
        _contentStack.SuspendLayout();
        _contentStack.Controls.Clear();
        _cards.Clear();

        string query = _txtSearch.Text.Trim();

        var groupsToShow = ToolCatalog.Groups
            .Where(g => _activeCategory == ToolCategory.All || g.Category == _activeCategory)
            .ToList();

        // Add in reverse because Dock = Top stacks bottom-up in ControlCollection
        var builtCards = new List<AdminCardPanel>();
        foreach (var group in groupsToShow)
        {
            var matchingItems = ToolCatalog.Items
                .Where(i => i.Category == group.Category)
                .Where(i => string.IsNullOrEmpty(query) ||
                            i.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                            i.Subtitle.Contains(query, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (matchingItems.Count == 0)
            {
                continue;
            }

            var card = new AdminCardPanel(group)
            {
                Dock = DockStyle.Top
            };

            var tiles = matchingItems.Select(item =>
            {
                var tile = new AdminTileButton(item);
                tile.Click += (_, _) => HandleToolClick(item);
                return tile;
            });

            card.SetTiles(tiles);
            card.ApplyTheme(_palette);
            builtCards.Add(card);
            _cards.Add(card);
        }

        for (int i = builtCards.Count - 1; i >= 0; i--)
        {
            _contentStack.Controls.Add(builtCards[i]);
        }

        _contentStack.Controls.Add(_calloutBar);
        _contentStack.ResumeLayout(true);
        UpdateCardLayouts();
    }

    private void UpdateCardLayouts()
    {
        int availableWidth = _contentScroll.ClientSize.Width - _contentScroll.Padding.Horizontal;
        foreach (var card in _cards)
        {
            card.UpdateColumns(availableWidth);
        }
    }

    private void HandleToolClick(ToolItem item)
    {
        OpenToolView(item);
    }

    private void OpenToolView(ToolItem item)
    {
        _activeToolItem = item;
        _lblFooterLeft.Text = $"Đang mở: {item.Title} — {item.Subtitle}";
        _lblBreadcrumb.Text = $"Dashboard  /  {item.Title}";

        _contentScroll.SuspendLayout();
        _contentStack.Visible = false;

        if (_subViewContainer is not null)
        {
            _contentScroll.Controls.Remove(_subViewContainer);
            _subViewContainer.Dispose();
        }

        _subViewContainer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = _palette.ContentBg
        };

        var backBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 42,
            BackColor = _palette.ContentBg,
            Padding = new Padding(0, 0, 0, 8)
        };

        var btnBack = new Button
        {
            Text = "← Quay lại Dashboard",
            AutoSize = true,
            Height = 32,
            Padding = new Padding(12, 0, 12, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = _palette.CardBg,
            ForeColor = _palette.TextPrimary,
            Font = new Font("Segoe UI Semibold", 9f, FontStyle.Regular),
            Cursor = Cursors.Hand
        };
        btnBack.FlatAppearance.BorderColor = _palette.CardBorder;
        btnBack.Click += (_, _) => CloseToolView();

        backBar.Controls.Add(btnBack);

        var view = ToolViewFactory.CreateView(item, _palette);
        _subViewContainer.Controls.Add(view);
        _subViewContainer.Controls.Add(backBar);

        _contentScroll.Controls.Add(_subViewContainer);
        _contentScroll.ResumeLayout(true);
    }

    private void CloseToolView()
    {
        _activeToolItem = null;
        if (_subViewContainer is null) return;

        _contentScroll.SuspendLayout();
        _contentScroll.Controls.Remove(_subViewContainer);
        _subViewContainer.Dispose();
        _subViewContainer = null;
        _contentStack.Visible = true;
        _contentScroll.ResumeLayout(true);

        var activeNav = _navButtons.FirstOrDefault(n => n.Category == _activeCategory);
        _lblBreadcrumb.Text = $"Dashboard  /  {activeNav?.NavTitle ?? "Tất cả công cụ"}";
        _lblFooterLeft.Text = "© Minh Hải — Tiện ích hỗ trợ cài đặt Windows - Office v5.0.0.5";
    }

    private void ToggleSidebar()
    {
        _isSidebarCollapsed = !_isSidebarCollapsed;
        int targetWidth = _isSidebarCollapsed ? SidebarCollapsedWidth : SidebarExpandedWidth;
        _sidebar.Width = targetWidth;

        foreach (var nav in _navButtons)
        {
            nav.IsCollapsed = _isSidebarCollapsed;
            nav.Width = targetWidth - 20;
        }

        _sidebarFooterLabel.Visible = !_isSidebarCollapsed;
        _sidebarHeader.Invalidate();
        UpdateCardLayouts();
        SaveAppSettings();
    }

    private void ToggleTheme()
    {
        _isDark = !_isDark;
        _palette = _isDark ? AdminLteTheme.Dark : AdminLteTheme.Light;
        _btnThemeToggle.Text = _isDark ? "\uE708" : "\uE706";
        ApplyTheme();
        if (_activeToolItem is not null)
        {
            OpenToolView(_activeToolItem);
        }
        SaveAppSettings();
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == FormWindowState.Maximized
            ? FormWindowState.Normal
            : FormWindowState.Maximized;
        _btnMax.Text = WindowState == FormWindowState.Maximized ? "\uE923" : "\uE922";
    }

    private void ApplyTheme()
    {
        BackColor = _palette.ContentBg;

        _sidebar.BackColor = _palette.SidebarBg;
        _sidebarHeader.BackColor = _palette.SidebarHeaderBg;
        _sidebarFooterLabel.BackColor = _palette.SidebarHeaderBg;
        _sidebarFooterLabel.ForeColor = _palette.SidebarMutedText;

        foreach (var nav in _navButtons)
        {
            nav.ApplyTheme(_palette);
        }

        _navbar.BackColor = _palette.NavbarBg;
        _lblBreadcrumb.ForeColor = _palette.TextPrimary;

        _searchBoxWrap.BackColor = _palette.NavbarBg;
        _txtSearch.BackColor = _palette.InputBg;
        _txtSearch.ForeColor = _palette.TextPrimary;

        foreach (var btn in new[] { _btnMenuToggle, _btnThemeToggle, _btnSettings, _btnMin, _btnMax, _btnClose })
        {
            btn.BackColor = _palette.NavbarBg;
            btn.ForeColor = _palette.TextPrimary;
            btn.FlatAppearance.MouseOverBackColor = btn == _btnClose
                ? _palette.Danger
                : (_palette.IsDark ? Color.FromArgb(56, 62, 72) : Color.FromArgb(233, 236, 239));
        }

        _contentScroll.BackColor = _palette.ContentBg;
        _contentStack.BackColor = _palette.ContentBg;
        _calloutBar.ApplyTheme(_palette);

        foreach (var card in _cards)
        {
            card.ApplyTheme(_palette);
        }

        _footer.BackColor = _palette.FooterBg;
        _lblFooterLeft.ForeColor = _palette.TextSecondary;
        _lblFooterRight.ForeColor = _palette.TextSecondary;

        _sidebarHeader.Invalidate();
        _searchBoxWrap.Invalidate();
    }

    private void SaveAppSettings()
    {
        var existing = AppSettingsService.Load();
        existing.IsDark = _isDark;
        existing.IsSidebarCollapsed = _isSidebarCollapsed;
        existing.ActiveCategory = (int)_activeCategory;
        existing.SearchText = _txtSearch.Text;
        existing.IsWindowMaximized = WindowState == FormWindowState.Maximized;
        if (WindowState == FormWindowState.Normal)
        {
            existing.WindowWidth = Width;
            existing.WindowHeight = Height;
        }
        AppSettingsService.Save(existing);
    }

    private void ShowSettingsMenu()
    {
        using var menu = new ContextMenuStrip();
        menu.Items.Add("Đồng bộ settings tài khoản", null, (_, _) =>
        {
            SaveAppSettings();
            MessageBox.Show(
                "Đã đồng bộ settings vào thư mục roaming của tài khoản Windows và OneDrive (nếu máy có OneDrive).",
                "Đồng bộ Settings",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        });
        menu.Items.Add("Tải settings tài khoản", null, (_, _) =>
        {
            ApplyImportedSettings(AppSettingsService.Load());
        });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Xuất settings ra file...", null, (_, _) =>
        {
            using var dialog = new SaveFileDialog
            {
                Title = "Xuất settings",
                Filter = "JSON settings (*.json)|*.json",
                FileName = "WinDao-AdminLTE-settings.json"
            };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                bool ok = AppSettingsService.Export(dialog.FileName);
                MessageBox.Show(
                    ok ? "Đã xuất settings ra file." : "Không thể xuất settings.",
                    "Xuất settings",
                    MessageBoxButtons.OK,
                    ok ? MessageBoxIcon.Information : MessageBoxIcon.Error);
            }
        });
        menu.Items.Add("Nhập settings từ file...", null, (_, _) =>
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Nhập settings",
                Filter = "JSON settings (*.json)|*.json"
            };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                var imported = AppSettingsService.Import(dialog.FileName);
                if (imported is null)
                {
                    MessageBox.Show("File settings không hợp lệ.", "Nhập settings", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                ApplyImportedSettings(imported);
                MessageBox.Show("Đã nhập settings.", "Nhập settings", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Khôi phục mặc định", null, (_, _) =>
        {
            if (MessageBox.Show("Khôi phục toàn bộ settings về mặc định?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                ApplyImportedSettings(new AppSettings());
                AppSettingsService.Save(new AppSettings());
            }
        });

        menu.Show(_btnSettings, new Point(0, _btnSettings.Height));
    }

    private void ApplyImportedSettings(AppSettings settings)
    {
        _isDark = settings.IsDark;
        _isSidebarCollapsed = settings.IsSidebarCollapsed;
        _activeCategory = Enum.IsDefined(typeof(ToolCategory), settings.ActiveCategory)
            ? (ToolCategory)settings.ActiveCategory
            : ToolCategory.All;
        _palette = _isDark ? AdminLteTheme.Dark : AdminLteTheme.Light;
        _txtSearch.Text = settings.SearchText;
        Size = new Size(
            Math.Clamp(settings.WindowWidth, 820, 3840),
            Math.Clamp(settings.WindowHeight, 560, 2160));
        WindowState = settings.IsWindowMaximized ? FormWindowState.Maximized : FormWindowState.Normal;

        _btnThemeToggle.Text = _isDark ? "\uE708" : "\uE706";
        _sidebar.Width = _isSidebarCollapsed ? SidebarCollapsedWidth : SidebarExpandedWidth;
        foreach (var nav in _navButtons)
        {
            nav.IsCollapsed = _isSidebarCollapsed;
            nav.Width = _sidebar.Width - 20;
        }
        _sidebarFooterLabel.Visible = !_isSidebarCollapsed;

        CloseToolView();
        UpdateNavActiveState();
        RebuildCards();
        ApplyTheme();
        LayoutNavbarRightControls();
        SaveAppSettings();
    }

    private void SidebarHeader_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        // Logo badge
        var logoRect = _isSidebarCollapsed
            ? new Rectangle((_sidebarHeader.Width - 32) / 2, 11, 32, 32)
            : new Rectangle(16, 11, 32, 32);

        using (var path = GraphicsHelper.CreateRoundedRect(logoRect, 8))
        using (var brush = new SolidBrush(_palette.Primary))
        {
            g.FillPath(brush, path);
        }

        using (var iconFont = new Font("Segoe MDL2 Assets", 13f, FontStyle.Regular))
        {
            TextRenderer.DrawText(
                g,
                "\uE770",
                iconFont,
                logoRect,
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding
            );
        }

        if (!_isSidebarCollapsed)
        {
            using var brandFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            TextRenderer.DrawText(
                g,
                "WinDao Admin",
                brandFont,
                new Rectangle(56, 0, _sidebarHeader.Width - 64, _sidebarHeader.Height),
                Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix
            );
        }
    }

    private void SearchBoxWrap_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, _searchBoxWrap.Width - 1, _searchBoxWrap.Height - 1);
        using var path = GraphicsHelper.CreateRoundedRect(rect, 6);
        using var bg = new SolidBrush(_palette.InputBg);
        using var border = new Pen(_palette.InputBorder, 1f);
        g.FillPath(bg, path);
        g.DrawPath(border, path);
    }

    // Window drag & edge resize support for borderless form
    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    private void DragWindow_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            if (e.Clicks == 2)
            {
                ToggleMaximize();
                return;
            }
            ReleaseCapture();
            SendMessage(Handle, 0xA1, 0x2, 0);
        }
    }

    protected override void WndProc(ref Message m)
    {
        const int wmNcHitTest = 0x84;
        const int grip = 8;

        if (m.Msg == wmNcHitTest && WindowState == FormWindowState.Normal)
        {
            base.WndProc(ref m);
            var pos = PointToClient(Cursor.Position);
            if (pos.X <= grip && pos.Y <= grip) { m.Result = (IntPtr)13; return; }
            if (pos.X >= ClientSize.Width - grip && pos.Y <= grip) { m.Result = (IntPtr)14; return; }
            if (pos.X <= grip && pos.Y >= ClientSize.Height - grip) { m.Result = (IntPtr)16; return; }
            if (pos.X >= ClientSize.Width - grip && pos.Y >= ClientSize.Height - grip) { m.Result = (IntPtr)17; return; }
            if (pos.X <= grip) { m.Result = (IntPtr)10; return; }
            if (pos.X >= ClientSize.Width - grip) { m.Result = (IntPtr)11; return; }
            if (pos.Y <= grip) { m.Result = (IntPtr)12; return; }
            if (pos.Y >= ClientSize.Height - grip) { m.Result = (IntPtr)15; return; }
            return;
        }

        base.WndProc(ref m);
    }
}
