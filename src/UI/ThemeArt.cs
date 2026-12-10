using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley.Menus;

namespace Shopwise.UI;

/// <summary>The frame art of a shop's visual theme, which the toolbar panel borrows so it matches the list frame.</summary>
internal sealed class ThemeArt
{
    private static readonly ConditionalWeakTable<ShopMenu.ShopCachedTheme, ThemeArt> Cache = new();
    private static ShopMenu.ShopCachedTheme? defaultTheme;

    private ThemeArt(ShopMenu.ShopCachedTheme theme)
    {
        BoxTexture = theme.WindowBorderTexture;
        BoxSource = theme.WindowBorderSourceRect;
    }

    /// <summary>The frame ShopMenu.draw draws around the stock list (WindowBorderTexture and WindowBorderSourceRect, at 4x).</summary>
    public Texture2D BoxTexture { get; }
    public Rectangle BoxSource { get; }

    public static ThemeArt For(ShopMenu menu)
    {
        ShopMenu.ShopCachedTheme theme = menu.VisualTheme ?? (defaultTheme ??= new ShopMenu.ShopCachedTheme(null));
        return Cache.GetValue(theme, t => new ThemeArt(t));
    }
}
