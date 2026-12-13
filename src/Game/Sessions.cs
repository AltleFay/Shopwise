using System.Runtime.CompilerServices;
using Shopwise.Logic;
using StardewValley.Menus;

namespace Shopwise.Game;

/// <summary>Finds the Shopwise session attached to an Item Shop menu.</summary>
internal static class Sessions
{
    private static readonly ConditionalWeakTable<ShopMenu, ShopSession> Table = new();

    /// <summary>The open session for this menu, or null when Shopwise leaves the menu vanilla.</summary>
    public static ShopSession? Get(ShopMenu menu) =>
        Table.TryGetValue(menu, out var session) ? session : null;

    /// <summary>Starts a session for a menu that Shopwise extends as <paramref name="kind"/>.</summary>
    internal static ShopSession Open(ShopMenu menu, ScreenKind kind)
    {
        // Start first: if it throws, the menu has no session and stays vanilla.
        var session = new ShopSession(menu, kind);
        session.Start();
        Table.AddOrUpdate(menu, session);
        return session;
    }

    /// <summary>Ends the menu's session, if it has one. A shop shown again later starts a fresh session.</summary>
    internal static void Close(ShopMenu menu)
    {
        if (!Table.TryGetValue(menu, out var session))
            return;
        Table.Remove(menu);
        session.Close();
    }
}
