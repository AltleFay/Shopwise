using System;

namespace Shopwise.Logic;

/// <summary>An axis-aligned rectangle in screen pixels.</summary>
public record Box(int X, int Y, int W, int H)
{
    /// <summary>True when the point lies inside the box. The left and top edges are inclusive, the right and bottom edges exclusive.</summary>
    public bool Contains(int x, int y) => x >= X && x < X + W && y >= Y && y < Y + H;

    public int Right => X + W;
    public int Bottom => Y + H;
}

/// <summary>
/// Where the toolbar sits. Above: in a framed panel joined to the top of the list frame, when the
/// screen has room for it. Edge: no panel; the controls sit across the list frame's top edge.
/// In both modes the controls end before vanilla's close button.
/// </summary>
public enum ToolbarMode { Above, Edge }

/// <summary>The toolbar geometry.</summary>
/// <param name="Mode">Which layout was used.</param>
/// <param name="Panel">
/// The visible part of the framed panel above the list frame (Above mode), or null (Edge mode).
/// The panel is drawn <see cref="ToolbarLayout.PanelOverlap"/> pixels taller, so the list frame's
/// top edge covers its bottom edge and the two read as one piece.
/// </param>
/// <param name="Bar">The strip that holds the controls. Clicks in it belong to the toolbar.</param>
/// <param name="Search">The Shop Search text box (vanilla text box height).</param>
/// <param name="Sort">The Sort drop-down, arrow button included.</param>
/// <param name="Category">The Category drop-down, arrow button included, or null where Storage Tabs take its place.</param>
/// <param name="Star">The favourites-filter toggle.</param>
public record ToolbarBoxes(ToolbarMode Mode, Box? Panel, Box Bar, Box Search, Box Sort, Box? Category, Box Star);

/// <summary>Computes the toolbar geometry from the vanilla menu's position.</summary>
public static class ToolbarLayout
{
    /// <summary>Height of the vanilla text box art (LooseSprites/textBox is 192x48), used for Shop Search.</summary>
    public const int SearchHeight = 48;

    /// <summary>Height of a vanilla OptionsDropDown, used for Sort, Category and the star toggle.</summary>
    public const int ControlHeight = 44;

    /// <summary>Width of the drop-down arrow button: its 10 px wide sprite drawn at 4x.</summary>
    public const int DropDownArrowWidth = 40;

    /// <summary>Space between the panel's frame and the controls, and between the controls and the list frame.</summary>
    public const int Padding = 12;

    /// <summary>Space between neighbouring controls.</summary>
    public const int Gap = 12;

    /// <summary>How far vanilla keeps content inside the shop frame: the stock rows start 16 px in.</summary>
    public const int FrameInset = 16;

    /// <summary>The panel's visible height above the list frame: frame, padding, the controls, padding.</summary>
    public const int PanelHeight = FrameInset + Padding + SearchHeight + Padding;

    /// <summary>
    /// How far the panel reaches under the list frame's top edge: one corner of an 18x18 shop
    /// frame (6 px) at 4x. The frame is drawn over it, so only one border shows at the join.
    /// </summary>
    public const int PanelOverlap = 24;

    /// <summary>Space kept between the panel and the top of the screen.</summary>
    public const int ScreenMargin = 4;

    /// <summary>The controls end this far left of the menu's right edge: vanilla's close button starts 36 px in, plus an 8 px gap.</summary>
    public const int CloseButtonClearance = 44;

    public const int SortWidth = 216;
    public const int CategoryWidth = 280;
    public const int StarSize = 44;

    /// <summary>In Edge mode the strip is centred on the frame's top edge.</summary>
    private const int EdgeLift = SearchHeight / 2;

    /// <summary>The smallest menu Y that leaves room for the panel above the list.</summary>
    public const int AboveMinMenuY = PanelHeight + ScreenMargin;

    /// <summary>
    /// Lays out the toolbar for a menu at (menuX, menuY) that is menuWidth pixels wide. Without
    /// Category, Shop Search takes its space.
    /// </summary>
    public static ToolbarBoxes Compute(int menuX, int menuY, int menuWidth, bool withCategory = true)
    {
        int left = menuX + FrameInset + Padding;
        int right = menuX + menuWidth - CloseButtonClearance;

        ToolbarMode mode;
        Box? panel;
        int stripY;
        if (menuY >= AboveMinMenuY)
        {
            mode = ToolbarMode.Above;
            panel = new Box(menuX, menuY - PanelHeight, menuWidth, PanelHeight);
            stripY = panel.Y + FrameInset + Padding;
        }
        else
        {
            mode = ToolbarMode.Edge;
            panel = null;
            stripY = Math.Max(0, menuY - EdgeLift);
        }

        var bar = new Box(left, stripY, Math.Max(0, right - left), SearchHeight);
        int controlY = stripY + (SearchHeight - ControlHeight) / 2;

        int starX = bar.Right - StarSize;
        Box? category = withCategory ? new Box(starX - Gap - CategoryWidth, controlY, CategoryWidth, ControlHeight) : null;
        int sortX = (category?.X ?? starX) - Gap - SortWidth;
        int searchWidth = Math.Max(0, sortX - Gap - left);

        return new ToolbarBoxes(
            mode,
            panel,
            bar,
            new Box(left, stripY, searchWidth, SearchHeight),
            new Box(sortX, controlY, SortWidth, ControlHeight),
            category,
            new Box(starX, controlY, StarSize, ControlHeight));
    }
}
