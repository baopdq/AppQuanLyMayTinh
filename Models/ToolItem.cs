namespace TienIchCaiWinAdminLTE.Models;

public enum ToolCategory
{
    All,
    System,
    BackupRestore,
    Install,
    Utilities
}

public sealed record ToolItem(
    string Id,
    string Title,
    string Subtitle,
    string Glyph,
    ToolCategory Category,
    Color AccentColor
);

public sealed record ToolGroupInfo(
    ToolCategory Category,
    string Title,
    string BadgeText,
    string Glyph,
    Color AccentColor
);
