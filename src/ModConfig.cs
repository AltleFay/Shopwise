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
    public ClickAction LeftClickAction { get; set; } = ClickAction.Buy1;
    public ClickAction RightClickAction { get; set; } = ClickAction.BulkPicker;
    public SButton FavouriteModifier { get; set; } = SButton.LeftAlt;
    public KeybindList BulkKey { get; set; } = new();
    public bool ShowHotkeyHints { get; set; } = false;

    // Big Purchase
    public bool ConfirmBigPurchases { get; set; } = true;
    public int ConfirmSharePercent { get; set; } = 25;
    public int ConfirmGoldFloor { get; set; } = 500;

    // Controller
    public SButton ControllerFavourite { get; set; } = SButton.ControllerY;
    public SButton ControllerSearch { get; set; } = SButton.ControllerBack;
    public SButton ControllerCategoryPrev { get; set; } = SButton.LeftShoulder;
    public SButton ControllerCategoryNext { get; set; } = SButton.RightShoulder;
    public SButton ControllerSortNext { get; set; } = SButton.RightStick;
    public SButton ControllerFavouritesFilter { get; set; } = SButton.LeftStick;

    public ConfirmSettings ToConfirmSettings() =>
        new(ConfirmBigPurchases, ConfirmSharePercent, ConfirmGoldFloor);
}
