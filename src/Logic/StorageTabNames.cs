namespace Shopwise.Logic;

/// <summary>Names the game's own Storage Tabs, which have an icon but no text.</summary>
public static class StorageTabNames
{
    /// <summary>The translation key for a tab whose icon starts at this point in the game's Cursors2 art, or null for any other icon.</summary>
    public static string? KeyFor(int iconX, int iconY) => (iconX, iconY) switch
    {
        (0, 48) => "tab.all",
        (16, 48) => "tab.hats",
        (32, 48) => "tab.shirts",
        (48, 48) => "tab.pants",
        (0, 64) => "tab.boots",
        (16, 64) => "tab.rings",
        _ => null,
    };
}
