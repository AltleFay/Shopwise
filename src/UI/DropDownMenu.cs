using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Shopwise.Game;
using Shopwise.Logic;
using StardewValley;
using StardewValley.Menus;

namespace Shopwise.UI;

/// <summary>
/// A single-choice list that opens under a toolbar button as a child menu of the shop.
/// A click on a row applies it and closes; a click outside or Esc closes without changes.
/// On a controller the d-pad moves between rows (scrolling past the ends), A picks the row and
/// B (the menu key) closes.
/// </summary>
internal sealed class DropDownMenu : IClickableMenu
{
    /// <summary>OptionsDropDown's row height: its list rows are as tall as the button (44).</summary>
    private const int RowHeight = 44;
    private const int MaxVisibleRows = 10;

    /// <summary>The border of OptionsDropDown's background at 4x (a 3x3 source with 1 px edges).</summary>
    private const int Border = 4;

    /// <summary>OptionsDropDown writes row text at (+4, +8).</summary>
    private const int TextX = 4;
    private const int TextY = 8;

    private const int ScrollArrowScale = 2;

    /// <summary>Room kept on the right of the rows for the scroll arrows when the list scrolls.</summary>
    private const int ScrollArrowRoom = 11 * ScrollArrowScale + 8;

    /// <summary>Snap ID of the first visible row slot; the others follow.</summary>
    private const int FirstSlotId = 301;

    private readonly IReadOnlyList<string> labels;
    private readonly int selected;
    private readonly Action<int> onPick;
    private readonly int visibleRows;
    private int firstRow;
    private int hoveredRow = -1;

    /// <summary>One snap target per visible row position. Scrolling changes the label under a slot, not the slot.</summary>
    private readonly List<ClickableComponent> slots = new();

    /// <summary>
    /// True while the controller's A button is still held from the press that opened the list.
    /// Game1 repeats a held A as clicks after 650 ms, which would pick the snapped row.
    /// </summary>
    private bool waitForAButtonRelease;

    /// <param name="anchor">The toolbar button the list opens under.</param>
    /// <param name="labels">The rows, top to bottom.</param>
    /// <param name="selected">The index of the current choice, highlighted.</param>
    /// <param name="onPick">Applies the picked row's index.</param>
    public DropDownMenu(Box anchor, IReadOnlyList<string> labels, int selected, Action<int> onPick)
    {
        Anchor = anchor;
        this.labels = labels;
        this.selected = selected;
        this.onPick = onPick;
        visibleRows = Math.Min(labels.Count, MaxVisibleRows);

        // As wide as the button's background (OptionsDropDown's list is), or wider for a long label.
        int widest = labels.Count == 0 ? 0 : labels.Max(label => (int)Math.Ceiling(Game1.smallFont.MeasureString(label).X));
        int arrowRoom = labels.Count > MaxVisibleRows ? ScrollArrowRoom : 0;
        width = Math.Min(Math.Max(anchor.W - ToolbarLayout.DropDownArrowWidth, widest + TextX + 12 + arrowRoom), Game1.uiViewport.Width);
        height = visibleRows * RowHeight;

        int viewportWidth = Game1.uiViewport.Width;
        int viewportHeight = Game1.uiViewport.Height;
        xPositionOnScreen = Math.Max(0, Math.Min(anchor.X, viewportWidth - width));
        yPositionOnScreen = anchor.Y + anchor.H;
        if (yPositionOnScreen + height > viewportHeight)
            yPositionOnScreen = Math.Max(0, Math.Min(anchor.Y - height, viewportHeight - height));

        // Open scrolled so the current choice is visible.
        if (selected >= visibleRows)
            firstRow = Math.Min(selected, labels.Count - visibleRows);

        for (int i = 0; i < visibleRows; i++)
        {
            slots.Add(new ClickableComponent(Rectangle.Empty, "Row" + i)
            {
                myID = FirstSlotId + i,
                // Past the ends, customSnapBehavior scrolls the list.
                upNeighborID = i > 0 ? FirstSlotId + i - 1 : ShopSession.CustomSnap,
                downNeighborID = i < visibleRows - 1 ? FirstSlotId + i + 1 : ShopSession.CustomSnap,
                fullyImmutable = true,
            });
        }
        PlaceSlots();

        // populateClickableComponentList only finds public fields, so list the slots directly.
        allClickableComponents = new List<ClickableComponent>(slots);
        waitForAButtonRelease = Game1.input.GetGamePadState().IsButtonDown(Buttons.A);
        if (Game1.options.SnappyMenus)
            snapToDefaultClickableComponent();
    }

    /// <summary>The toolbar button this list opens under. The toolbar draws its arrow as open while this list shows.</summary>
    public Box Anchor { get; }

    /// <summary>The controller starts on the current choice, or the top row when it is not listed.</summary>
    public override void snapToDefaultClickableComponent()
    {
        int slot = selected - firstRow;
        currentlySnappedComponent = slots.Count == 0 ? null : slots[slot >= 0 && slot < slots.Count ? slot : 0];
        snapCursorToCurrentSnappedComponent();
    }

    /// <summary>Up on the top slot or Down on the bottom slot scrolls the list; the cursor stays on the slot.</summary>
    protected override void customSnapBehavior(int direction, int oldRegion, int oldID)
    {
        int next = direction switch
        {
            0 => firstRow - 1,
            2 => firstRow + 1,
            _ => firstRow,
        };
        if (next != firstRow && next >= 0 && next + visibleRows <= labels.Count)
        {
            firstRow = next;
            Game1.playSound("shiny4");
        }
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (waitForAButtonRelease)
            return;

        // The scroll arrows sit inside the top and bottom rows, so they are tested first.
        if (ScrollArrowBounds(up: true) is Rectangle upArrow && upArrow.Contains(x, y))
        {
            receiveScrollWheelAction(1);
            return;
        }
        if (ScrollArrowBounds(up: false) is Rectangle downArrow && downArrow.Contains(x, y))
        {
            receiveScrollWheelAction(-1);
            return;
        }

        int row = RowAt(x, y);
        if (row >= 0)
        {
            Game1.playSound("smallSelect");
            Close();
            onPick(row);
            return;
        }

        if (!isWithinBounds(x, y))
        {
            Game1.playSound("bigDeSelect");
            Close();
        }
    }

    public override void receiveRightClick(int x, int y, bool playSound = true)
    {
        if (!isWithinBounds(x, y))
            Close();
    }

    public override void receiveKeyPress(Keys key)
    {
        if (key == Keys.Escape || Game1.options.doesInputListContain(Game1.options.menuButton, key))
        {
            Game1.playSound("bigDeSelect");
            Close();
        }
        else if (Game1.options.SnappyMenus)
        {
            base.receiveKeyPress(key); // controller navigation between the rows
        }
    }

    public override void update(GameTime time)
    {
        base.update(time);
        if (waitForAButtonRelease && !Game1.input.GetGamePadState().IsButtonDown(Buttons.A))
            waitForAButtonRelease = false;
    }

    public override void receiveScrollWheelAction(int direction)
    {
        if (labels.Count <= MaxVisibleRows)
            return;
        int next = Math.Max(0, Math.Min(labels.Count - visibleRows, firstRow + (direction > 0 ? -1 : 1)));
        if (next != firstRow)
        {
            firstRow = next;
            Game1.playSound("shiny4");
        }
    }

    public override void performHoverAction(int x, int y)
    {
        hoveredRow = RowAt(x, y);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        // The shop forwards resizes here. The toolbar button this list hangs from moved with the
        // shop, so the list closes without a change rather than following it; the player opens it again.
        Close();
    }

    /// <summary>
    /// Draws like an open OptionsDropDown (OptionsDropDown.draw): its background box, a Wheat
    /// staminaRect behind the highlighted row and smallFont text at (+4, +8). The highlighted row
    /// is the hovered one (the cursor's on a controller), else the current choice.
    /// </summary>
    public override void draw(SpriteBatch b)
    {
        drawTextureBox(b, Game1.mouseCursors, OptionsDropDown.dropDownBGSource, xPositionOnScreen, yPositionOnScreen, width, height, Color.White, 4f, drawShadow: false);

        int highlighted = hoveredRow >= 0 ? hoveredRow : selected;
        int arrowRoom = labels.Count > visibleRows ? ScrollArrowRoom : 0;
        var inner = new Rectangle(xPositionOnScreen + Border, yPositionOnScreen + Border, width - 2 * Border, height - 2 * Border);
        for (int i = 0; i < visibleRows; i++)
        {
            int row = firstRow + i;
            var rowBounds = new Rectangle(xPositionOnScreen, yPositionOnScreen + i * RowHeight, width, RowHeight);

            if (row == highlighted)
                b.Draw(Game1.staminaRect, Rectangle.Intersect(rowBounds, inner), new Rectangle(0, 0, 1, 1), Color.Wheat);

            string text = VanillaUi.Ellipsize(Game1.smallFont, labels[row], width - TextX - 12 - arrowRoom);
            b.DrawString(Game1.smallFont, text, new Vector2(rowBounds.X + TextX, rowBounds.Y + TextY), Game1.textColor);
        }

        // Small arrows on the right edge show that more rows are hidden above or below.
        if (ScrollArrowBounds(up: true) is Rectangle upArrow)
            DrawScrollArrow(b, VanillaUi.ScrollUpSource, upArrow);
        if (ScrollArrowBounds(up: false) is Rectangle downArrow)
            DrawScrollArrow(b, VanillaUi.ScrollDownSource, downArrow);

        drawMouse(b);
    }

    /// <summary>Puts each snap slot on its visible row.</summary>
    private void PlaceSlots()
    {
        for (int i = 0; i < slots.Count; i++)
            slots[i].bounds = new Rectangle(xPositionOnScreen, yPositionOnScreen + i * RowHeight, width, RowHeight);
    }

    /// <summary>The label index under the point, or -1.</summary>
    private int RowAt(int x, int y)
    {
        int left = xPositionOnScreen;
        int top = yPositionOnScreen;
        if (x < left || x >= left + width || y < top)
            return -1;
        if (ScrollArrowBounds(up: true)?.Contains(x, y) == true || ScrollArrowBounds(up: false)?.Contains(x, y) == true)
            return -1;
        int i = (y - top) / RowHeight;
        return i < visibleRows ? firstRow + i : -1;
    }

    /// <summary>
    /// Where the up or down scroll arrow is drawn, or null while there are no hidden rows on that
    /// side. Drawing and clicking both use this, so a click on an arrow scrolls instead of picking
    /// the row under it.
    /// </summary>
    private Rectangle? ScrollArrowBounds(bool up)
    {
        if (up ? firstRow <= 0 : firstRow + visibleRows >= labels.Count)
            return null;
        Rectangle source = up ? VanillaUi.ScrollUpSource : VanillaUi.ScrollDownSource;
        int w = source.Width * ScrollArrowScale;
        int h = source.Height * ScrollArrowScale;
        int x = xPositionOnScreen + width - Border - 4 - w;
        int y = up ? yPositionOnScreen + Border + 4 : yPositionOnScreen + height - Border - 4 - h;
        return new Rectangle(x, y, w, h);
    }

    private void DrawScrollArrow(SpriteBatch b, Rectangle source, Rectangle bounds)
    {
        b.Draw(Game1.mouseCursors, new Vector2(bounds.X, bounds.Y), source, Color.White, 0f, Vector2.Zero, ScrollArrowScale, SpriteEffects.None, 1f);
    }

    private void Close()
    {
        ChildMenu.Exit(this);
    }
}
