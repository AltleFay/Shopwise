using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace Shopwise.UI;

/// <summary>
/// Vanilla sprites and draw calls Shopwise reuses so its controls look native. Every source rect
/// and offset here is copied from the game's own code (Stardew Valley 1.6.15); the comment names
/// the vanilla member it comes from.
/// </summary>
internal static class VanillaUi
{
    /// <summary>The gold quality star (Item.drawInMenu: quality 2 is (338 + 8, 400, 8, 8)).</summary>
    public static readonly Rectangle GoldStarSource = new(346, 400, 8, 8);

    /// <summary>The silver quality star (Item.drawInMenu: quality 1 is (338, 400, 8, 8)). Shopwise's "off" star.</summary>
    public static readonly Rectangle SilverStarSource = new(338, 400, 8, 8);

    /// <summary>OptionsButton.draw's button art in Game1.mouseCursors, drawn at 4x.</summary>
    public static readonly Rectangle TextButtonSource = new(432, 439, 9, 9);

    /// <summary>The divider under a tooltip's bold title, in Game1.menuTexture (IClickableMenu.drawHoverText).</summary>
    public static readonly Rectangle TooltipDividerSource = new(44, 300, 4, 4);

    /// <summary>The default shop theme's scroll arrows in Game1.mouseCursors (ShopMenu.ShopCachedTheme defaults).</summary>
    public static readonly Rectangle ScrollUpSource = new(421, 459, 11, 12);
    public static readonly Rectangle ScrollDownSource = new(421, 472, 11, 12);

    /// <summary>Vanilla's text box art, as NumberSelectionMenu loads it. The texture is 192x48.</summary>
    public const string TextBoxTextureAsset = "LooseSprites\\textBox";

    /// <summary>Greyed-out alpha, as OptionsButton and OptionsDropDown use for a greyed-out element.</summary>
    public const float GreyedAlpha = 0.33f;

    /// <summary>Text colour for placeholder and hint lines: the vanilla text colour, faded.</summary>
    public static Color HintColor => Game1.textColor * 0.55f;

    /// <summary>A tooltip box: IClickableMenu.drawTextureBox's short overload, which draws Game1.menuTexture (0, 256, 60, 60) at scale 1 with a shadow, as drawHoverText does.</summary>
    public static void DrawTooltipBox(SpriteBatch b, int x, int y, int width, int height)
    {
        IClickableMenu.drawTextureBox(b, x, y, width, height, Color.White);
    }

    /// <summary>A tooltip's bold title: dialogueFont with two shadow passes in textShadowColor, as drawHoverText draws boldTitleText.</summary>
    public static void DrawBoldTitle(SpriteBatch b, string text, Vector2 position)
    {
        b.DrawString(Game1.dialogueFont, text, position + new Vector2(2f, 2f), Game1.textShadowColor);
        b.DrawString(Game1.dialogueFont, text, position + new Vector2(0f, 2f), Game1.textShadowColor);
        b.DrawString(Game1.dialogueFont, text, position, Game1.textColor);
    }

    /// <summary>The line drawHoverText draws under a bold title.</summary>
    public static void DrawDivider(SpriteBatch b, int x, int y, int width)
    {
        b.Draw(Game1.menuTexture, new Rectangle(x, y, width, 4), TooltipDividerSource, Color.White);
    }

    /// <summary>
    /// A text button in OptionsButton's art, with a smallFont label at scale 1 centred in it.
    /// Hovered buttons are tinted Wheat (the tint OptionsDropDown gives its open arrow); disabled
    /// ones are greyed out the way OptionsButton greys out.
    /// </summary>
    public static void DrawTextButton(SpriteBatch b, Rectangle bounds, string label, bool enabled, bool hovered)
    {
        float alpha = enabled ? 1f : GreyedAlpha;
        Color tint = enabled && hovered ? Color.Wheat : Color.White;
        IClickableMenu.drawTextureBox(b, Game1.mouseCursors, TextButtonSource, bounds.X, bounds.Y, bounds.Width, bounds.Height, tint * alpha, 4f, drawShadow: enabled);

        SpriteFont font = Game1.smallFont;
        label = Ellipsize(font, label, bounds.Width - 24);
        Vector2 size = font.MeasureString(label);
        var position = new Vector2(bounds.Center.X - (int)(size.X / 2f), bounds.Y + (bounds.Height - SmallFontVisualHeight) / 2 - SmallFontTopBearing);
        Utility.drawTextWithShadow(b, label, font, position, Game1.textColor * alpha);
    }

    /// <summary>
    /// Draws an amount and its currency icon, the way a shop row draws its price: the number,
    /// then the shop's currency coin from Game1.mouseCursors (193 + currency * 9, 373, 9, 10)
    /// (ShopMenu.draw). The coin is drawn at 3x to match smallFont. Returns the drawn width.
    /// </summary>
    public static int DrawAmountWithCurrency(SpriteBatch b, string amount, int currency, int x, int y)
    {
        Utility.drawTextWithShadow(b, amount, Game1.smallFont, new Vector2(x, y), Game1.textColor);
        int textWidth = (int)Game1.smallFont.MeasureString(amount).X;
        const float scale = 3f;
        var source = new Rectangle(193 + currency * 9, 373, 9, 10);
        Utility.drawWithShadow(b, Game1.mouseCursors, new Vector2(x + textWidth + 8, y), source, Color.White, 0f, Vector2.Zero, scale, shadowIntensity: 0.35f);
        return textWidth + 8 + (int)(source.Width * scale);
    }

    /// <summary>
    /// Draws an amount and an item icon after it, the way a shop row draws its trade item price
    /// (ShopMenu.draw: ItemRegistry data texture and source rect, with a shadow). The icon is
    /// drawn at 2x to match smallFont. Returns the drawn width.
    /// </summary>
    public static int DrawAmountWithItem(SpriteBatch b, string amount, string itemId, int x, int y)
    {
        Utility.drawTextWithShadow(b, amount, Game1.smallFont, new Vector2(x, y), Game1.textColor);
        int textWidth = (int)Game1.smallFont.MeasureString(amount).X;
        var data = ItemRegistry.GetDataOrErrorItem(itemId);
        Rectangle source = data.GetSourceRect();
        float scale = 32f / Math.Max(source.Width, source.Height);
        Utility.drawWithShadow(b, data.GetTexture(), new Vector2(x + textWidth + 8, y - 2), source, Color.White, 0f, Vector2.Zero, scale, shadowIntensity: 0.35f);
        return textWidth + 8 + (int)(source.Width * scale);
    }

    /// <summary>
    /// Where smallFont's capital letters start below the draw position, and how tall they are
    /// (SmallFont.xnb: glyph cropping puts the cap top at 4 px and the baseline at 24 px).
    /// </summary>
    public const int SmallFontTopBearing = 4;
    public const int SmallFontVisualHeight = 20;

    /// <summary>The Y to draw a smallFont line at so its capitals are centred in [top, top + height).</summary>
    public static int SmallFontY(int top, int height) => top + (height - SmallFontVisualHeight) / 2 - SmallFontTopBearing;

    /// <summary>Cuts text that is wider than maxWidth and ends it with "...". Text is never shrunk.</summary>
    public static string Ellipsize(SpriteFont font, string text, int maxWidth)
    {
        if (maxWidth <= 0)
            return "";
        if (font.MeasureString(text).X <= maxWidth)
            return text;
        const string dots = "...";
        if (font.MeasureString(dots).X > maxWidth)
            return "";
        while (text.Length > 0 && font.MeasureString(text + dots).X > maxWidth)
            text = text.Substring(0, text.Length - 1);
        return text.TrimEnd() + dots;
    }
}
