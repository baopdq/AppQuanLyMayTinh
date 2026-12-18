namespace TienIchCaiWinAdminLTE.Theme;

public sealed class AdminLtePalette
{
    public bool IsDark { get; init; }

    // Layout surfaces
    public Color SidebarBg { get; init; }
    public Color SidebarHeaderBg { get; init; }
    public Color SidebarHoverBg { get; init; }
    public Color SidebarActiveBg { get; init; }
    public Color SidebarText { get; init; }
    public Color SidebarMutedText { get; init; }

    public Color NavbarBg { get; init; }
    public Color NavbarBorder { get; init; }
    public Color ContentBg { get; init; }
    public Color FooterBg { get; init; }

    // Cards & Tiles
    public Color CardBg { get; init; }
    public Color CardBorder { get; init; }
    public Color TileBg { get; init; }
    public Color TileHoverBg { get; init; }
    public Color TileBorder { get; init; }

    // Text
    public Color TextPrimary { get; init; }
    public Color TextSecondary { get; init; }

    // Inputs
    public Color InputBg { get; init; }
    public Color InputBorder { get; init; }

    // Banner
    public Color NoticeBg { get; init; }
    public Color NoticeBorder { get; init; }
    public Color NoticeText { get; init; }

    // Brand accents (AdminLTE 3/4)
    public Color Primary { get; } = Color.FromArgb(0, 123, 255);     // #007BFF
    public Color Success { get; } = Color.FromArgb(40, 167, 69);     // #28A745
    public Color Warning { get; } = Color.FromArgb(243, 156, 18);    // #F39C12
    public Color Info { get; } = Color.FromArgb(23, 162, 184);       // #17A2B8
    public Color Danger { get; } = Color.FromArgb(220, 53, 69);      // #DC3545
}

public static class AdminLteTheme
{
    public static readonly AdminLtePalette Dark = new()
    {
        IsDark = true,
        SidebarBg = Color.FromArgb(33, 37, 41),          // #212529
        SidebarHeaderBg = Color.FromArgb(26, 29, 33),    // #1A1D21
        SidebarHoverBg = Color.FromArgb(52, 58, 64),     // #343A40
        SidebarActiveBg = Color.FromArgb(0, 123, 255),   // #007BFF
        SidebarText = Color.FromArgb(222, 226, 230),     // #DEE2E6
        SidebarMutedText = Color.FromArgb(148, 157, 167),

        NavbarBg = Color.FromArgb(39, 43, 49),           // #272B31
        NavbarBorder = Color.FromArgb(54, 60, 68),
        ContentBg = Color.FromArgb(24, 27, 31),          // #181B1F
        FooterBg = Color.FromArgb(33, 37, 41),

        CardBg = Color.FromArgb(35, 39, 46),             // #23272E
        CardBorder = Color.FromArgb(52, 58, 67),
        TileBg = Color.FromArgb(43, 48, 56),             // #2B3038
        TileHoverBg = Color.FromArgb(53, 60, 71),        // #353C47
        TileBorder = Color.FromArgb(62, 69, 81),

        TextPrimary = Color.FromArgb(241, 243, 245),
        TextSecondary = Color.FromArgb(165, 174, 184),

        InputBg = Color.FromArgb(46, 51, 59),
        InputBorder = Color.FromArgb(68, 75, 86),

        NoticeBg = Color.FromArgb(25, 53, 42),
        NoticeBorder = Color.FromArgb(40, 167, 69),
        NoticeText = Color.FromArgb(132, 225, 168)
    };

    public static readonly AdminLtePalette Light = new()
    {
        IsDark = false,
        SidebarBg = Color.FromArgb(52, 58, 64),          // #343A40 (classic AdminLTE dark sidebar)
        SidebarHeaderBg = Color.FromArgb(43, 48, 53),
        SidebarHoverBg = Color.FromArgb(73, 80, 87),
        SidebarActiveBg = Color.FromArgb(0, 123, 255),
        SidebarText = Color.FromArgb(233, 236, 239),
        SidebarMutedText = Color.FromArgb(173, 181, 189),

        NavbarBg = Color.FromArgb(255, 255, 255),
        NavbarBorder = Color.FromArgb(222, 226, 230),
        ContentBg = Color.FromArgb(244, 246, 249),       // #F4F6F9
        FooterBg = Color.FromArgb(255, 255, 255),

        CardBg = Color.FromArgb(255, 255, 255),
        CardBorder = Color.FromArgb(222, 226, 230),
        TileBg = Color.FromArgb(248, 249, 250),          // #F8F9FA
        TileHoverBg = Color.FromArgb(237, 244, 255),     // #EDF4FF
        TileBorder = Color.FromArgb(222, 226, 230),

        TextPrimary = Color.FromArgb(33, 37, 41),        // #212529
        TextSecondary = Color.FromArgb(108, 117, 125),   // #6C757D

        InputBg = Color.FromArgb(241, 243, 245),
        InputBorder = Color.FromArgb(206, 212, 218),

        NoticeBg = Color.FromArgb(232, 247, 237),
        NoticeBorder = Color.FromArgb(40, 167, 69),
        NoticeText = Color.FromArgb(21, 87, 36)
    };
}
