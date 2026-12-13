using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Shopwise.Game;
using Shopwise.Logic;
using StardewValley;
using StardewValley.Menus;

namespace Shopwise.UI;

/// <summary>
/// Draws the toolbar: a panel in the shop's own frame art joined to the top of the stock list,
/// holding Shop Search (a vanilla text box), the Sort and Category drop-downs (drawn like the
/// Options menu's drop-downs) and the favourites-filter toggle.
/// </summary>
internal static class ToolbarRenderer
{
    /// <summary>
    /// Draws the panel behind the controls (Above mode only). With <paramref name="underFrame"/> it
    /// is called just before vanilla draws the list frame, and reaches under the frame's top edge,
    /// so the frame covers the panel's bottom edge and the two read as one piece. Otherwise (the
    /// fallback when that hook could not be placed) it is drawn over the frame and stops where the
    /// first stock row starts.
    /// </summary>
    public static void DrawPanel(SpriteBatch b, ShopSession session, bool underFrame)
    {
        if (session.Layout.Panel is not { } panel)
            return;

        ThemeArt art = ThemeArt.For(session.Menu);
        int height = panel.H + (underFrame ? ToolbarLayout.PanelOverlap : ToolbarLayout.FrameInset);
        // Under the frame, the frame hides the shadow except down the left side, where it joins
        // the frame's own shadow. Over the frame, the bottom shadow would fall on the first row.
        IClickableMenu.drawTextureBox(b, art.BoxTexture, art.BoxSource, panel.X, panel.Y, panel.W, height, Color.White, 4f, drawShadow: underFrame);
    }

    /// <summary>Draws the toolbar controls. Their tooltips come later, from <see cref="HoverText"/>.</summary>
    public static void Draw(SpriteBatch b, ShopSession session)
    {
        ShopMenu menu = session.Menu;
        ToolbarBoxes boxes = session.Layout;

        int mouseX = Game1.getOldMouseX();
        int mouseY = Game1.getOldMouseY();
        IClickableMenu? popup = menu.GetChildMenu();
        bool Hovered(Box box) => popup is null && box.Contains(mouseX, mouseY);
        bool Active(Box box) => Hovered(box) || (popup is DropDownMenu dropDown && dropDown.Anchor == box);

        DrawSearch(b, session, boxes.Search);

        DrawDropDownButton(b, boxes.Sort, SortButtonLabel(session.Query.Sort), Active(boxes.Sort));

        if (boxes.Category is { } categoryBox)
        {
            string category = session.Query.CategoryKey is { } key ? CategoryLabel(key) : I18n("category.all");
            DrawDropDownButton(b, categoryBox, category, Active(categoryBox));
        }

        DrawStarToggle(b, boxes.Star, session.Query.FavouritesOnly, Hovered(boxes.Star));
    }

    /// <summary>The tooltip for the favourites toggle or the Storage Tab under the cursor, or null when there is none or a popup is open.</summary>
    public static string? HoverText(ShopSession session)
    {
        ShopMenu menu = session.Menu;
        if (menu.GetChildMenu() is not null)
            return null;

        int mouseX = Game1.getOldMouseX();
        int mouseY = Game1.getOldMouseY();
        if (session.Layout.Star.Contains(mouseX, mouseY))
            return I18n("toolbar.favouritesOnly");
        return session.Kind == ScreenKind.FurnitureStorage
            && menu.tabButtons.Find(tab => tab.containsPoint(mouseX, mouseY)) is { } hoveredTab
                ? TabName(hoveredTab)
                : null;
    }

    /// <summary>A Storage Tab's name: the text its mod gave it, else the name of the game's own icon, else null.</summary>
    private static string? TabName(ShopMenu.ShopTabClickableTextureComponent tab)
    {
        if (!string.IsNullOrEmpty(tab.hoverText))
            return tab.hoverText;
        return ReferenceEquals(tab.texture, Game1.mouseCursors2) && StorageTabNames.KeyFor(tab.sourceRect.X, tab.sourceRect.Y) is { } key
            ? I18n(key)
            : null;
    }

    /// <summary>Where a row's Favourite star sits: the top right corner, above the price coin vanilla draws below it.</summary>
    public static Rectangle RowStarBounds(Rectangle row) => new(row.Right - 48, row.Y + 8, 32, 28);

    /// <summary>
    /// Draws the Favourite star on the visible stock rows: gold on every Favourite, and on the
    /// hovered row of a non-Favourite a silver star (a faded gold one while the star itself is
    /// hovered) to show it can be clicked.
    /// </summary>
    public static void DrawRowStars(SpriteBatch b, ShopSession session)
    {
        ShopMenu menu = session.Menu;
        if (menu.GetChildMenu() is not null || ModEntry.ModHelper.Reflection.GetField<bool>(menu, "scrolling").GetValue())
            return;

        int mouseX = Game1.getOldMouseX();
        int mouseY = Game1.getOldMouseY();
        for (int k = 0; k < menu.forSaleButtons.Count; k++)
        {
            int index = menu.currentItemIndex + k;
            if (index >= menu.forSale.Count)
                continue;

            Rectangle row = menu.forSaleButtons[k].bounds;
            bool rowHovered = row.Contains(mouseX, mouseY);
            bool favourite = session.Favourites.Contains(ItemFactsReader.FavouriteKey(menu.forSale[index]));
            if (!favourite && !rowHovered)
                continue;

            Rectangle hit = RowStarBounds(row);
            const float scale = 3f;
            int size = (int)(VanillaUi.GoldStarSource.Width * scale);
            var position = new Vector2(hit.X + (hit.Width - size) / 2, hit.Y + (hit.Height - size) / 2);
            bool starHovered = hit.Contains(mouseX, mouseY);
            Rectangle source = favourite || starHovered ? VanillaUi.GoldStarSource : VanillaUi.SilverStarSource;
            Color color = !favourite && starHovered ? Color.White * 0.7f : Color.White;
            b.Draw(Game1.mouseCursors, position, source, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        }
    }

    /// <summary>The full label of a Sort mode for drop-down rows, e.g. sort.nameAsc for NameAsc.</summary>
    public static string SortLabel(SortMode sort) => I18n("sort." + SortKeyName(sort));

    /// <summary>The short label of a Sort mode that fits the toolbar's Sort button, e.g. sort.button.nameAsc.</summary>
    public static string SortButtonLabel(SortMode sort) => I18n("sort.button." + SortKeyName(sort));

    /// <summary>The Sort mode's i18n key part: the enum name with a lower-case first letter.</summary>
    private static string SortKeyName(SortMode sort)
    {
        string name = sort.ToString();
        return char.ToLowerInvariant(name[0]) + name.Substring(1);
    }

    /// <summary>The display name of a Category key, e.g. category.seeds.crop.</summary>
    public static string CategoryLabel(string categoryKey) => I18n("category." + categoryKey);

    /// <summary>
    /// Shop Search is the session's vanilla TextBox, drawn by its own Draw (vanilla text box art,
    /// smallFont text, blinking caret). An empty box shows a faded placeholder.
    /// </summary>
    private static void DrawSearch(SpriteBatch b, ShopSession session, Box box)
    {
        TextBox textBox = session.SearchBox;
        textBox.X = box.X;
        textBox.Y = box.Y;
        textBox.Width = box.W;
        textBox.Draw(b);

        if (textBox.Text.Length == 0)
        {
            // TextBox.Draw writes text at (X + 16, Y + 12) and puts the caret at X + 18, 4 px wide;
            // the placeholder starts just past the caret so the two never overlap.
            const int placeholderX = 16 + 10;
            string placeholder = VanillaUi.Ellipsize(Game1.smallFont, I18n("search.placeholder"), box.W - placeholderX - 16);
            b.DrawString(Game1.smallFont, placeholder, new Vector2(box.X + placeholderX, box.Y + 12), VanillaUi.HintColor);
        }
    }

    /// <summary>
    /// A closed OptionsDropDown (OptionsDropDown.draw): the background box, smallFont text at
    /// (+4, +8) and the arrow button right after it. The arrow turns Wheat while the button is
    /// hovered or its list is open, as vanilla tints it while open.
    /// </summary>
    private static void DrawDropDownButton(SpriteBatch b, Box box, string label, bool active)
    {
        int backgroundWidth = box.W - ToolbarLayout.DropDownArrowWidth;
        IClickableMenu.drawTextureBox(b, Game1.mouseCursors, OptionsDropDown.dropDownBGSource, box.X, box.Y, backgroundWidth, box.H, Color.White, 4f, drawShadow: false);

        string text = VanillaUi.Ellipsize(Game1.smallFont, label, backgroundWidth - 12);
        b.DrawString(Game1.smallFont, text, new Vector2(box.X + 4, box.Y + 8), Game1.textColor);

        b.Draw(Game1.mouseCursors, new Vector2(box.X + backgroundWidth, box.Y), OptionsDropDown.dropDownButtonSource, active ? Color.Wheat : Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 0.88f);
    }

    /// <summary>The favourites-filter toggle: a square on the drop-down background with a gold star when on and a silver star when off.</summary>
    private static void DrawStarToggle(SpriteBatch b, Box box, bool on, bool hovered)
    {
        IClickableMenu.drawTextureBox(b, Game1.mouseCursors, OptionsDropDown.dropDownBGSource, box.X, box.Y, box.W, box.H, hovered ? Color.Wheat : Color.White, 4f, drawShadow: false);

        const float scale = 4f;
        Rectangle source = on ? VanillaUi.GoldStarSource : VanillaUi.SilverStarSource;
        int size = (int)(source.Width * scale);
        var position = new Vector2(box.X + (box.W - size) / 2, box.Y + (box.H - size) / 2);
        b.Draw(Game1.mouseCursors, position, source, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }

    private static string I18n(string key) => ModEntry.ModHelper.Translation.Get(key);
}
