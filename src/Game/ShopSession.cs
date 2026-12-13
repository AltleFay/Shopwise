using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Microsoft.Xna.Framework;
using Shopwise.Logic;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;

namespace Shopwise.Game;

/// <summary>
/// Shopwise's state for one open Item Shop: the Shop Search box, Category, Sort and Favourites,
/// and the filtered list it writes into the vanilla menu. It never draws.
/// </summary>
internal sealed class ShopSession
{
    private const string FavouritesKey = "AltleFayMG.Shopwise/Favourites";
    private const string SortKeyPrefix = "AltleFayMG.Shopwise/Sort/";

    /// <summary>Snap IDs of the toolbar controls, clear of vanilla's shop IDs (inventory 0-35, rows 3546+, arrows 97865/106, tabs 99999+, close 9175502).</summary>
    internal const int SearchSnapId = 871601;
    internal const int SortSnapId = 871602;
    internal const int CategorySnapId = 871603;
    internal const int StarSnapId = 871604;

    /// <summary>Vanilla's "custom snap" neighbour ID: the menu's customSnapBehavior decides (ShopMenu and the drop-down scroll their list).</summary>
    internal const int CustomSnap = -7777;

    private readonly StockOrder<ISalable> stockOrder = new();

    /// <summary>The list this session last wrote to Menu.forSale, to notice when vanilla replaces it.</summary>
    private List<ISalable>? appliedList;
    private int appliedStockCount = -1;

    /// <summary>Vanilla's protected ShopMenu.currentTab.</summary>
    private readonly IReflectedField<int> currentTab;

    /// <summary>The Storage Tab the list was last built for, to tell a tab switch from a restock.</summary>
    private int appliedTab;

    /// <summary>True when the player clicked into Shop Search while type-anywhere is off.</summary>
    private bool searchFocused;

    private ToolbarBoxes? layout;
    private (int X, int Y, int W) layoutKey;

    /// <summary>The toolbar controls as snap targets for controller navigation, left to right.</summary>
    private readonly ClickableComponent[] toolbarComponents;

    /// <summary>The toolbar control the controller last stood on, where Up from the top row returns to.</summary>
    private int lastToolbarSnapId = SearchSnapId;

    public ShopSession(ShopMenu menu, ScreenKind kind)
    {
        Menu = menu;
        Kind = kind;
        currentTab = ModEntry.ModHelper.Reflection.GetField<int>(menu, "currentTab");
        Query = new ShopQuery("", null, false, SortMode.Default);
        Favourites = new HashSet<string>();
        // Vanilla text box art, loaded as NumberSelectionMenu loads it; the constructor sets
        // Height to the texture's 48 px. The toolbar draws the box with TextBox.Draw.
        SearchBox = new TextBox(Game1.content.Load<Microsoft.Xna.Framework.Graphics.Texture2D>(UI.VanillaUi.TextBoxTextureAsset), null, Game1.smallFont, Game1.textColor)
        {
            limitWidth = true,
        };
        SearchBox.OnEnterPressed += _ => { };
        SearchBox.TitleText = ModEntry.ModHelper.Translation.Get("search.placeholder");

        bool hasCategory = kind == ScreenKind.ItemShop;
        var components = new List<ClickableComponent>
        {
            ToolbarComponent(SearchSnapId, "Search", left: -1, right: SortSnapId),
            ToolbarComponent(SortSnapId, "Sort", left: SearchSnapId, right: hasCategory ? CategorySnapId : StarSnapId),
        };
        if (hasCategory)
            components.Add(ToolbarComponent(CategorySnapId, "Category", left: SortSnapId, right: StarSnapId));
        components.Add(ToolbarComponent(StarSnapId, "Star", left: hasCategory ? CategorySnapId : SortSnapId, right: -1));
        toolbarComponents = components.ToArray();
    }

    /// <summary>A toolbar snap target: Down goes to the top stock row. Its links never change, so vanilla may not rewrite them.</summary>
    private static ClickableComponent ToolbarComponent(int id, string name, int left, int right) =>
        new(Rectangle.Empty, name)
        {
            myID = id,
            leftNeighborID = left,
            rightNeighborID = right,
            upNeighborID = -1,
            downNeighborID = ShopMenu.region_shopButtonModifier,
            fullyImmutable = true,
        };

    public ShopMenu Menu { get; }

    /// <summary>Whether this is an Item Shop or Furniture Storage.</summary>
    public ScreenKind Kind { get; }

    /// <summary>The player is on a controller, by the test vanilla's TextBox uses before it opens the on-screen keyboard.</summary>
    public static bool UsingGamepad => Game1.options.gamepadControls && !Game1.lastCursorMotionWasMouse;

    /// <summary>The selected Storage Tab's place in Menu.tabButtons.</summary>
    public int CurrentTab => currentTab.GetValue();

    public ShopQuery Query { get; private set; }

    public HashSet<string> Favourites { get; }

    /// <summary>The Shop Search text box. ToolbarRenderer draws it with its own Draw; the game feeds it typed text while it is selected.</summary>
    public TextBox SearchBox { get; }

    /// <summary>Every stock item, one row each, from the last Refresh.</summary>
    private IReadOnlyList<ShopRow> rows = Array.Empty<ShopRow>();

    /// <summary>The Category keys the shop sells, in display order, from the last Refresh.</summary>
    public IReadOnlyList<string> CategoriesPresent { get; private set; } = Array.Empty<string>();

    /// <summary>
    /// The current Category's place in the Category drop-down: 0 for All, else 1 + its place in
    /// <see cref="CategoriesPresent"/>, or -1 for a chosen Category that sold out.
    /// </summary>
    public int CategoryChoice =>
        Query.CategoryKey is { } key ? (IndexOf(CategoriesPresent, key) is var i and >= 0 ? i + 1 : -1) : 0;

    /// <summary>The toolbar geometry for the menu's current position.</summary>
    public ToolbarBoxes Layout
    {
        get
        {
            var key = (Menu.xPositionOnScreen, Menu.yPositionOnScreen, Menu.width);
            if (layout is null || key != layoutKey)
            {
                layout = ToolbarLayout.Compute(key.Item1, key.Item2, key.Item3, withCategory: Kind == ScreenKind.ItemShop);
                layoutKey = key;
            }
            return layout;
        }
    }

    /// <summary>Loads the saved Favourites and Sort, starts with Category All and an empty Shop Search, and fills the list.</summary>
    internal void Start()
    {
        Favourites.UnionWith(FavouriteCodec.Decode(ReadModData(FavouritesKey)));
        Query = new ShopQuery("", null, false, ControllerRules.ReadSort(ReadModData(SortKey), Kind));
        SyncSearchBoxBounds();
        SearchBox.Text = "";
        appliedTab = CurrentTab;
        Refresh();
        SyncSnapComponents();

        if (ModEntry.Config.TypeAnywhere)
        {
            SearchBox.Selected = true;
            Game1.keyboardDispatcher.Subscriber = SearchBox;
        }
    }

    /// <summary>Rebuilds Menu.forSale from the stock order and the query, and scrolls back to the top.</summary>
    public void Refresh() => Refresh(keepScroll: false);

    /// <summary>
    /// Rebuilds Menu.forSale from the stock order and the query. With <paramref name="keepScroll"/>
    /// the list stays where it was scrolled (clamped to the new length), as after a purchase;
    /// otherwise it scrolls back to the top.
    /// </summary>
    public void Refresh(bool keepScroll)
    {
        int index = Menu.currentItemIndex;
        Rebuild();
        Menu.currentItemIndex = keepScroll
            ? Math.Max(0, Math.Min(index, Menu.forSale.Count - ShopMenu.itemsPerPage))
            : 0;
        Menu.updateSaleButtonNeighbors();
        ModEntry.ModHelper.Reflection.GetMethod(Menu, "setScrollBarToCurrentIndex").Invoke();
    }

    /// <summary>
    /// Runs after vanilla's applyTab on Furniture Storage. Vanilla calls it for a tab switch and,
    /// with the same tab, after the player stores an item. Both put the tab's unfiltered items in the
    /// list and scroll to the top. A new tab starts at the top; otherwise the list goes back to
    /// <paramref name="scrollBefore"/>.
    /// </summary>
    internal void OnTabApplied(int scrollBefore)
    {
        int tab = CurrentTab;
        bool switched = tab != appliedTab;
        appliedTab = tab;
        if (!switched)
            Menu.currentItemIndex = scrollBefore;
        Refresh(keepScroll: !switched);
    }

    public void SetSearch(string search)
    {
        search ??= "";
        if (SearchBox.Text != search)
            SearchBox.Text = search;
        if (Query.Search == search)
            return;
        Query = Query with { Search = search };
        Refresh();
    }

    /// <summary>Sets the Category filter. Null means All.</summary>
    public void SetCategory(string? categoryKey)
    {
        if (Query.CategoryKey == categoryKey)
            return;
        Query = Query with { CategoryKey = categoryKey };
        Refresh();
    }

    /// <summary>Sets the Sort and remembers it for this shop in the save.</summary>
    public void SetSort(SortMode sort)
    {
        WriteModData(SortKey, sort.ToString());
        if (Query.Sort == sort)
            return;
        Query = Query with { Sort = sort };
        Refresh();
    }

    /// <summary>Moves the Category by <paramref name="delta"/> through All plus the Categories present, wrapping around.</summary>
    public void StepCategory(int delta)
    {
        IReadOnlyList<string> keys = CategoriesPresent;
        // A chosen Category that sold out has no place (-1), which steps as from All.
        int next = ControllerRules.Step(CategoryChoice, keys.Count + 1, delta);
        SetCategory(next == 0 ? null : keys[next - 1]);
    }

    /// <summary>Moves the Storage Tab by <paramref name="delta"/>, wrapping around. Vanilla switches the tab and plays its sound.</summary>
    public void StepTab(int delta)
    {
        int count = Menu.tabButtons.Count;
        if (count > 1)
            Menu.switchTab(ControllerRules.Step(CurrentTab, count, delta));
    }

    /// <summary>Moves to the next Sort, wrapping around, and remembers it.</summary>
    public void CycleSort() => SetSort(ControllerRules.NextSort(Query.Sort, Kind));

    /// <summary>
    /// The stock row the player has selected: on a controller with snappy menus, the row the
    /// cursor is snapped to; otherwise the row under the cursor. False while the shop's safety
    /// timer runs, as vanilla ignores row clicks then.
    /// </summary>
    public bool TryGetSelectedRow([NotNullWhen(true)] out ISalable? item, out Rectangle rowBounds)
    {
        item = null;
        rowBounds = Rectangle.Empty;
        if (Menu.safetyTimer > 0)
            return false;

        int k = -1;
        if (Game1.options.SnappyMenus && Menu.currentlySnappedComponent is { } snapped)
        {
            k = Menu.forSaleButtons.IndexOf(snapped);
            // A window resize rebuilds the rows. Shopwise's resize postfix re-snaps to the new row,
            // but if that failed the cursor may still stand on an old row object, which still
            // carries its row ID (3546 + row).
            if (k < 0 && snapped.myID >= ShopMenu.region_shopButtonModifier && snapped.myID < ShopMenu.region_shopButtonModifier + Menu.forSaleButtons.Count)
                k = snapped.myID - ShopMenu.region_shopButtonModifier;
        }
        else
        {
            // SMAPI raises input events outside the game's UI mode, where the default is world zoom
            // coordinates. Rows are laid out in UI coordinates, so ask for those.
            int x = Game1.getMouseX(ui_scale: true), y = Game1.getMouseY(ui_scale: true);
            k = Menu.forSaleButtons.FindIndex(button => button.containsPoint(x, y));
        }

        int index = Menu.currentItemIndex + k;
        if (k < 0 || index >= Menu.forSale.Count)
            return false;
        item = Menu.forSale[index];
        rowBounds = Menu.forSaleButtons[k].bounds;
        return item is not null;
    }

    public void ToggleFavouritesFilter()
    {
        Query = Query with { FavouritesOnly = !Query.FavouritesOnly };
        Refresh();
    }

    /// <summary>Adds or removes the item's Favourite and saves the set. With the favourites filter on, the list is refreshed and keeps its scroll position.</summary>
    public void ToggleFavourite(ISalable item)
    {
        string key = ItemFactsReader.FavouriteKey(item);
        if (!Favourites.Remove(key))
            Favourites.Add(key);
        WriteModData(FavouritesKey, FavouriteCodec.Encode(Favourites));

        // A row that stops matching leaves the view, so the list is rebuilt where the player is scrolled.
        if (Query.FavouritesOnly)
            Refresh(keepScroll: true);
    }

    /// <summary>
    /// Opens the game's on-screen keyboard on Shop Search, for a controller. Selecting the box
    /// doesn't open it here: with type-anywhere on the box is already selected, and the game only
    /// opens it from TextBox.Update, which the toolbar never calls.
    /// </summary>
    public void OpenOnScreenKeyboard()
    {
        if (Menu.GetChildMenu() is not null || Game1.textEntry is not null)
            return;

        FocusSearch();
        if (!SearchBox.Selected)
            return;

        // Stand on the Search box: a list change while typing can then never move the cursor
        // (updateSaleButtonNeighbors re-snaps the cursor when the snapped row disappears), and
        // the cursor returns here when the keyboard closes.
        if (Menu.allClickableComponents is not null)
        {
            SyncSnapComponents();
            Menu.currentlySnappedComponent = toolbarComponents[0];
            lastToolbarSnapId = SearchSnapId;
        }
        Game1.showTextEntry(SearchBox);
    }

    /// <summary>True when the component is one of the toolbar's controller snap targets.</summary>
    internal bool IsToolbarComponent(ClickableComponent? component) =>
        component is not null && Array.IndexOf(toolbarComponents, component) >= 0;

    /// <summary>Puts keyboard focus in Shop Search (a click on the box when type-anywhere is off).</summary>
    public void FocusSearch()
    {
        searchFocused = true;
        if (Menu.GetChildMenu() is null)
            SearchBox.Selected = true;
    }

    /// <summary>Takes keyboard focus out of Shop Search when type-anywhere is off.</summary>
    public void BlurSearch()
    {
        searchFocused = false;
        if (!ModEntry.Config.TypeAnywhere)
            SearchBox.Selected = false;
    }

    /// <summary>Releases the keyboard if Shop Search still holds it.</summary>
    public void Close()
    {
        searchFocused = false;
        if (Game1.keyboardDispatcher.Subscriber == SearchBox)
            Game1.keyboardDispatcher.Subscriber = null;
        SearchBox.Selected = false;
    }

    /// <summary>Runs once per tick while this shop is the active menu.</summary>
    internal void Tick()
    {
        // Vanilla replaces forSale with the full stock after a sale (buyback), and buying
        // removes stock. Re-apply the query, keeping the scroll position.
        if (!ReferenceEquals(Menu.forSale, appliedList) || Menu.itemPriceAndStock.Count != appliedStockCount)
            Refresh(keepScroll: true);

        SyncSearchBoxBounds();
        SyncSnapComponents();
        UpdateKeyboardFocus();

        if (SearchBox.Text != Query.Search)
            SetSearch(SearchBox.Text);
    }

    private string SortKey => SortKeyPrefix + (Menu.ShopId ?? "unknown");

    /// <summary>Shop Search holds the keyboard while no popup is open, if type-anywhere is on or the player clicked into it.</summary>
    private void UpdateKeyboardFocus()
    {
        bool wanted = Menu.GetChildMenu() is null && (ModEntry.Config.TypeAnywhere || searchFocused);
        if (wanted && !SearchBox.Selected)
        {
            // Don't steal the keyboard from something else that holds it.
            if (Game1.keyboardDispatcher.Subscriber is null)
                SearchBox.Selected = true;
        }
        else if (!wanted && SearchBox.Selected)
        {
            SearchBox.Selected = false;
        }
    }

    /// <summary>
    /// Keeps the text box on the toolbar's Search box. TextBox.Draw draws its art Width pixels
    /// wide and refuses text wider than Width - 21, so typing stops before the text reaches the
    /// box's right edge. Height stays the art's 48 px, also for the on-screen keyboard's copy.
    /// </summary>
    private void SyncSearchBoxBounds()
    {
        Box search = Layout.Search;
        SearchBox.X = search.X;
        SearchBox.Y = search.Y;
        SearchBox.Width = search.W;
    }

    /// <summary>
    /// Keeps the toolbar snap targets on the toolbar and in the menu's snap list. The game builds
    /// that list from the menu's own fields (when a controller is in use at opening, or on the
    /// first controller move), so the toolbar is added after it.
    /// </summary>
    internal void SyncSnapComponents()
    {
        ToolbarBoxes boxes = Layout;
        foreach (ClickableComponent component in toolbarComponents)
        {
            Box? box = component.myID switch
            {
                SearchSnapId => boxes.Search,
                SortSnapId => boxes.Sort,
                CategorySnapId => boxes.Category,
                _ => boxes.Star,
            };
            if (box is not null)
                SetBounds(component, box);
        }

        if (Menu.allClickableComponents is { } all && !all.Contains(toolbarComponents[0]))
            all.AddRange(toolbarComponents);

        if (Array.IndexOf(toolbarComponents, Menu.currentlySnappedComponent) >= 0)
            lastToolbarSnapId = Menu.currentlySnappedComponent.myID;

        ApplySnapLinks();
    }

    /// <summary>
    /// Links the top stock row Up to the toolbar while the list is scrolled to the top. Further
    /// down, the row keeps vanilla's custom snap, which scrolls the list up. Vanilla's
    /// updateSaleButtonNeighbors resets the link after every scroll and refresh, so this runs
    /// after it too.
    /// </summary>
    internal void ApplySnapLinks()
    {
        if (Menu.forSaleButtons.Count == 0)
            return;
        Menu.forSaleButtons[0].upNeighborID = Menu.currentItemIndex == 0 ? lastToolbarSnapId : CustomSnap;
    }

    private static void SetBounds(ClickableComponent component, Box box) =>
        component.bounds = new Rectangle(box.X, box.Y, box.W, box.H);

    private void Rebuild()
    {
        IReadOnlyList<ISalable> ordered;
        if (Kind == ScreenKind.FurnitureStorage)
        {
            ordered = StoredItemsOnTab();
            rows = ShopRows.Build(Menu, ordered, StoredIndexes());
        }
        else
        {
            stockOrder.Sync(Menu.itemPriceAndStock.Keys);
            ordered = stockOrder.Ordered;
            rows = ShopRows.Build(Menu, ordered);
            CategoriesPresent = ShopFilter.CategoriesPresent(rows);
        }

        IReadOnlyList<int> shown = ShopFilter.Apply(rows, Query, Favourites);
        List<ISalable> list = Menu.forSale;
        list.Clear();
        list.AddRange(shown.Select(i => ordered[i]));

        appliedList = list;
        appliedStockCount = Menu.itemPriceAndStock.Count;
    }

    /// <summary>The stored items the current Storage Tab shows, in the order vanilla sorted them.</summary>
    private List<ISalable> StoredItemsOnTab()
    {
        int tab = CurrentTab;
        Func<ISalable, bool>? filter = tab >= 0 && tab < Menu.tabButtons.Count ? Menu.tabButtons[tab].Filter : null;
        return Menu.itemPriceAndStock.Keys.Where(item => filter is null || filter(item)).ToList();
    }

    /// <summary>Each stored item's place in the furniture, which adds new items at the end. Null when the menu doesn't say which furniture it shows.</summary>
    private Dictionary<ISalable, int>? StoredIndexes()
    {
        if (Menu.source is not StorageFurniture furniture)
            return null;

        var indexes = new Dictionary<ISalable, int>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < furniture.heldItems.Count; i++)
        {
            if (furniture.heldItems[i] is { } item)
                indexes[item] = i;
        }
        return indexes;
    }

    private static int IndexOf(IReadOnlyList<string> list, string value)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == value)
                return i;
        }
        return -1;
    }

    private static string? ReadModData(string key) =>
        Game1.player.modData.TryGetValue(key, out string value) ? value : null;

    private static void WriteModData(string key, string value) =>
        Game1.player.modData[key] = value;
}
