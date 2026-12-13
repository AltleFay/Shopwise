using Shopwise.Logic;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;

namespace Shopwise;

/// <summary>Player settings stored in config.json.</summary>
public sealed class ModConfig
{
    // Search
    public bool TypeAnywhere { get; set; } = true;

    // Clicks
    // Stored as text: an enum property would make SMAPI refuse the whole file over one unknown name.
    // Read them through LeftClick() and RightClick().
    public string LeftClickAction { get; set; } = nameof(ClickAction.Buy1);
    public string RightClickAction { get; set; } = nameof(ClickAction.BulkPicker);
    public SButton FavouriteModifier { get; set; } = SButton.LeftAlt;
    public KeybindList BulkKey { get; set; } = new();
    public bool ShowHotkeyHints { get; set; } = false;

    // Big Purchase
    public bool ConfirmBigPurchases { get; set; } = true;
    public int ConfirmSharePercent { get; set; } = 25;
    public int ConfirmGoldFloor { get; set; } = 500;

    // Furniture Storage
    public bool StorageToolbar { get; set; } = true;

    // Controller
    public SButton ControllerFavourite { get; set; } = SButton.ControllerY;
    public SButton ControllerSearch { get; set; } = SButton.ControllerBack;
    public SButton ControllerCategoryPrev { get; set; } = SButton.LeftShoulder;
    public SButton ControllerCategoryNext { get; set; } = SButton.RightShoulder;
    public SButton ControllerSortNext { get; set; } = SButton.RightStick;
    public SButton ControllerFavouritesFilter { get; set; } = SButton.LeftStick;

    /// <summary>The plain left-click action; an unknown name in config.json counts as the default.</summary>
    public ClickAction LeftClick() => ClickActions.Parse(LeftClickAction, ClickAction.Buy1);

    /// <summary>The right-click action; an unknown name in config.json counts as the default.</summary>
    public ClickAction RightClick() => ClickActions.Parse(RightClickAction, ClickAction.BulkPicker);

    public ConfirmSettings ToConfirmSettings() =>
        new(ConfirmBigPurchases, ConfirmSharePercent, ConfirmGoldFloor);
}
