using System;
using HarmonyLib;
using Shopwise.Game;
using Shopwise.Integrations;
using Shopwise.Logic;
using Shopwise.Patches;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace Shopwise;

public sealed class ModEntry : Mod
{
    /// <summary>The loaded player settings, for patches. Read it at use time: a GMCM reset swaps the object.</summary>
    internal static ModConfig Config { get; private set; } = new();

    /// <summary>The mod helper, for reflection and translations outside this class.</summary>
    internal static IModHelper ModHelper { get; private set; } = null!;

    /// <summary>The mod's log, for patches and sessions.</summary>
    internal static IMonitor Log { get; private set; } = null!;

    public override void Entry(IModHelper helper)
    {
        ModHelper = helper;
        Log = Monitor;
        Config = helper.ReadConfig<ModConfig>();

        var harmony = new Harmony(ModManifest.UniqueID);
        ShopMenuPatches.Apply(harmony);
        KeyboardPatches.Apply(harmony);

        helper.Events.GameLoop.GameLaunched += OnGameLaunched;
        helper.Events.Display.MenuChanged += OnMenuChanged;
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.Input.ButtonPressed += OnButtonPressed;
        Monitor.Log("Shopwise loaded", LogLevel.Trace);
    }

    /// <summary>Logs an error once per distinct message, so a bug in a per-frame hook doesn't flood the log.</summary>
    internal static void LogErrorOnce(string where, Exception ex) =>
        Log.LogOnce($"{where} failed: {ex}", LogLevel.Error);

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        ConfigMenu.Register(Helper, ModManifest, () => Config, c => Config = c);
    }

    private void OnMenuChanged(object? sender, MenuChangedEventArgs e)
    {
        // Separate guards: a failure closing the old session must not stop the next shop's session.
        try
        {
            if (e.OldMenu is ShopMenu oldShop)
                Sessions.Close(oldShop);
        }
        catch (Exception ex)
        {
            LogErrorOnce("Closing the shop session", ex);
        }

        try
        {
            if (e.NewMenu is ShopMenu shop && Sessions.Get(shop) is null)
            {
                bool isStorageShop = Helper.Reflection.GetField<bool>(shop, "_isStorageShop").GetValue();
                ScreenKind kind = ShopEligibility.Classify(shop.ShopId, isStorageShop, shop.tabButtons?.Count ?? 0, shop.readOnly, Config.StorageToolbar);
                if (kind != ScreenKind.None)
                    Sessions.Open(shop, kind);
            }
        }
        catch (Exception ex)
        {
            LogErrorOnce("Opening the shop session", ex);
        }
    }

    /// <summary>
    /// The controller buttons for the toolbar and the Favourite on the selected row. They act only
    /// on the shop itself: with a popup or the on-screen keyboard open, the button goes to that.
    /// A handled button is suppressed, so vanilla never sees it: the game maps Y to the menu key,
    /// and an unsuppressed Y would close the shop.
    /// </summary>
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (Game1.activeClickableMenu is not ShopMenu shop
            || Sessions.Get(shop) is not { } session
            || shop.GetChildMenu() is not null
            || Game1.textEntry is not null)
            return;

        try
        {
            ModConfig config = Config;
            SButton button = e.Button;
            if (button == SButton.None
                || !ControllerRules.HandlesPress(button.TryGetController(out _), session.SearchBox.Selected))
                return;

            if (button == config.ControllerFavourite)
            {
                // With no stock row selected the button does nothing, but it still never closes the shop.
                if (session.TryGetSelectedRow(out ISalable? item, out _))
                {
                    Game1.playSound("smallSelect");
                    session.ToggleFavourite(item);
                }
            }
            else if (button == config.ControllerSearch)
            {
                if (button.TryGetController(out _))
                    session.OpenOnScreenKeyboard();
                else
                    session.FocusSearch();
            }
            else if (button == config.ControllerCategoryPrev)
            {
                StepCategoryOrTab(session, -1);
            }
            else if (button == config.ControllerCategoryNext)
            {
                StepCategoryOrTab(session, 1);
            }
            else if (button == config.ControllerSortNext)
            {
                Game1.playSound("shwip");
                session.CycleSort();
            }
            else if (button == config.ControllerFavouritesFilter)
            {
                Game1.playSound("smallSelect");
                session.ToggleFavouritesFilter();
            }
            else
            {
                return;
            }

            Helper.Input.Suppress(button);
        }
        catch (Exception ex)
        {
            LogErrorOnce("Handling a controller button in the shop", ex);
        }
    }

    /// <summary>The previous and next buttons step the Category in an Item Shop and the Storage Tab on Furniture Storage.</summary>
    private static void StepCategoryOrTab(ShopSession session, int delta)
    {
        if (session.Kind == ScreenKind.FurnitureStorage)
        {
            session.StepTab(delta);
            return;
        }
        Game1.playSound("shwip");
        session.StepCategory(delta);
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (Game1.activeClickableMenu is not ShopMenu shop || Sessions.Get(shop) is not { } session)
            return;

        try
        {
            session.Tick();
        }
        catch (Exception ex)
        {
            LogErrorOnce("Updating the shop session", ex);
        }
    }
}
