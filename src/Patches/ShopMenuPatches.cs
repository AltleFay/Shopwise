using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Shopwise.Game;
using Shopwise.Logic;
using Shopwise.UI;
using StardewModdingAPI;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Menus;

namespace Shopwise.Patches;

/// <summary>
/// Hooks the vanilla ShopMenu. Every hook does nothing for a menu without a Shopwise session, and
/// any error falls back to vanilla so a Shopwise bug never breaks a shop.
/// </summary>
internal static class ShopMenuPatches
{
    /// <summary>True when the draw transpiler placed the toolbar before the tooltip pass. If not, the draw postfix draws it instead.</summary>
    private static bool toolbarInjected;

    /// <summary>True when the draw transpiler routed vanilla's out-of-stock check through <see cref="ShowsOutOfStock"/>.</summary>
    private static bool outOfStockReplaced;

    /// <summary>True when the draw transpiler placed the toolbar panel just before vanilla draws the list frame. If not, the panel is drawn over the frame.</summary>
    private static bool panelInjected;

    public static void Apply(Harmony harmony)
    {
        harmony.Patch(
            original: AccessTools.Method(typeof(ShopMenu), nameof(ShopMenu.draw), new[] { typeof(SpriteBatch) }),
            prefix: new HarmonyMethod(typeof(ShopMenuPatches), nameof(Draw_Prefix)),
            transpiler: new HarmonyMethod(typeof(ShopMenuPatches), nameof(Draw_Transpiler)),
            postfix: new HarmonyMethod(typeof(ShopMenuPatches), nameof(Draw_Postfix)),
            finalizer: new HarmonyMethod(typeof(ShopMenuPatches), nameof(Draw_Finalizer)));

        harmony.Patch(
            original: AccessTools.Method(typeof(ShopMenu), nameof(ShopMenu.receiveKeyPress)),
            prefix: new HarmonyMethod(typeof(ShopMenuPatches), nameof(ReceiveKeyPress_Prefix)));

        harmony.Patch(
            original: AccessTools.Method(typeof(ShopMenu), nameof(ShopMenu.receiveLeftClick)),
            prefix: new HarmonyMethod(typeof(ShopMenuPatches), nameof(ReceiveLeftClick_Prefix)));

        harmony.Patch(
            original: AccessTools.Method(typeof(ShopMenu), nameof(ShopMenu.receiveRightClick)),
            prefix: new HarmonyMethod(typeof(ShopMenuPatches), nameof(ReceiveRightClick_Prefix)));

        harmony.Patch(
            original: AccessTools.Method(typeof(ShopMenu), nameof(ShopMenu.updateSaleButtonNeighbors)),
            postfix: new HarmonyMethod(typeof(ShopMenuPatches), nameof(UpdateSaleButtonNeighbors_Postfix)));

        harmony.Patch(
            original: AccessTools.Method(typeof(ShopMenu), nameof(ShopMenu.applyTab)),
            prefix: new HarmonyMethod(typeof(ShopMenuPatches), nameof(ApplyTab_Prefix)),
            postfix: new HarmonyMethod(typeof(ShopMenuPatches), nameof(ApplyTab_Postfix)));

        harmony.Patch(
            original: AccessTools.Method(typeof(ShopMenu), nameof(ShopMenu.gameWindowSizeChanged), new[] { typeof(Rectangle), typeof(Rectangle) }),
            postfix: new HarmonyMethod(typeof(ShopMenuPatches), nameof(GameWindowSizeChanged_Postfix)));
    }

    /*********
    ** Controller snapping
    *********/
    /// <summary>Vanilla resets the stock rows' links after every scroll and refresh; this puts the top row's link to the toolbar back.</summary>
    private static void UpdateSaleButtonNeighbors_Postfix(ShopMenu __instance)
    {
        try
        {
            Sessions.Get(__instance)?.ApplySnapLinks();
        }
        catch (Exception ex)
        {
            ModEntry.LogErrorOnce("Linking the toolbar for controller navigation", ex);
        }
    }

    /*********
    ** Storage Tabs
    *********/
    /// <summary>Remembers the scroll position, which vanilla's applyTab resets.</summary>
    private static void ApplyTab_Prefix(ShopMenu __instance, out int __state) => __state = __instance.currentItemIndex;

    /// <summary>Puts Shop Search, the sort and the favourites filter back over the tab's items.</summary>
    private static void ApplyTab_Postfix(ShopMenu __instance, int __state)
    {
        try
        {
            if (Sessions.Get(__instance) is { Kind: ScreenKind.FurnitureStorage } session)
                session.OnTabApplied(__state);
        }
        catch (Exception ex)
        {
            ModEntry.LogErrorOnce("Filtering a storage tab", ex);
        }
    }

    /*********
    ** Window resize
    *********/
    /// <summary>
    /// Game1 sends a resize only to the active menu, so the shop passes it on to an open Shopwise
    /// popup. Vanilla's resize also rebuilds the stock rows and scroll arrows without their snap
    /// IDs, which breaks controller navigation between rows; this puts them back first.
    /// </summary>
    private static void GameWindowSizeChanged_Postfix(ShopMenu __instance, Rectangle oldBounds, Rectangle newBounds)
    {
        if (Sessions.Get(__instance) is not { } session)
            return;

        try
        {
            RestoreSnapNavigation(__instance, session);
        }
        catch (Exception ex)
        {
            ModEntry.LogErrorOnce("Restoring controller navigation after a window resize", ex);
        }

        // After the shop, so a popup that re-snaps the cursor to its own buttons wins.
        try
        {
            __instance.GetChildMenu()?.gameWindowSizeChanged(oldBounds, newBounds);
        }
        catch (Exception ex)
        {
            ModEntry.LogErrorOnce("Laying out a popup after a window resize", ex);
        }
    }

    /// <summary>
    /// Gives the rebuilt rows and arrows the snap IDs and links ShopMenu.Initialize gives them,
    /// rebuilds the snap list (which still holds the old objects), adds the toolbar back, and moves
    /// the controller cursor onto the new component with the old ID.
    /// </summary>
    private static void RestoreSnapNavigation(ShopMenu menu, ShopSession session)
    {
        const int upArrowId = 97865;
        const int downArrowId = 106;
        ClickableComponent? snapped = menu.currentlySnappedComponent;
        int snappedId = snapped?.myID ?? -500;

        for (int i = 0; i < menu.forSaleButtons.Count; i++)
        {
            ClickableComponent row = menu.forSaleButtons[i];
            row.myID = ShopMenu.region_shopButtonModifier + i;
            row.rightNeighborID = upArrowId;
            row.fullyImmutable = true;
        }
        if (menu.upArrow is { } up)
        {
            up.myID = upArrowId;
            up.downNeighborID = downArrowId;
            up.leftNeighborID = ShopMenu.region_shopButtonModifier;
        }
        if (menu.downArrow is { } down)
        {
            down.myID = downArrowId;
            down.upNeighborID = upArrowId;
            down.leftNeighborID = ShopMenu.region_shopButtonModifier;
        }

        menu.populateClickableComponentList();
        session.SyncSnapComponents();

        bool resnap = Game1.options.SnappyMenus && snapped is not null;
        if (resnap)
        {
            menu.currentlySnappedComponent = session.IsToolbarComponent(snapped)
                ? snapped
                : menu.getComponentWithID(snappedId) ?? menu.getComponentWithID(ShopMenu.region_shopButtonModifier);
        }

        // Relinks the rows Up and Down, and moves the cursor off a row that now has no item.
        menu.updateSaleButtonNeighbors();

        // With a popup open the cursor belongs to the popup, which re-snaps it itself.
        if (resnap && menu.GetChildMenu() is null)
            menu.snapCursorToCurrentSnappedComponent();
    }

    /*********
    ** Drawing
    *********/
    /// <summary>
    /// Routes draw's <c>if (IsOutOfStock())</c> through <see cref="ShowsOutOfStock"/>, inserts a
    /// call to <see cref="DrawPanel"/> just before vanilla draws the list frame (so the frame's
    /// top edge covers the panel's bottom edge), and inserts a call to <see cref="DrawToolbar"/>
    /// just before vanilla's tooltip pass (<c>if (hoverText != "")</c>), so the controls sit over
    /// the frame but under the tooltip, and vanilla still draws the cursor last.
    /// </summary>
    private static IEnumerable<CodeInstruction> Draw_Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        toolbarInjected = false;
        outOfStockReplaced = false;
        panelInjected = false;
        try
        {
            // Only this call site changes: IsOutOfStock itself stays vanilla for everyone else.
            MethodInfo isOutOfStock = AccessTools.Method(typeof(ShopMenu), nameof(ShopMenu.IsOutOfStock));
            MethodInfo outOfStockHook = AccessTools.Method(typeof(ShopMenuPatches), nameof(ShowsOutOfStock));
            foreach (CodeInstruction instruction in code)
            {
                if (instruction.Calls(isOutOfStock))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = outOfStockHook;
                    outOfStockReplaced = true;
                }
            }
            if (!outOfStockReplaced)
                ModEntry.Log.Log("Couldn't find the out-of-stock check in ShopMenu.draw; an empty search shows vanilla's out-of-stock text.", LogLevel.Warn);
        }
        catch (Exception ex)
        {
            ModEntry.LogErrorOnce("Patching ShopMenu.draw (out-of-stock text)", ex);
        }

        try
        {
            // The frame call is drawTextureBox(b, visualTheme.WindowBorderTexture, ...): it starts
            // with ldarg.1 (b) and a ldloc of the theme, right before the WindowBorderTexture getter.
            MethodInfo borderTexture = AccessTools.PropertyGetter(typeof(ShopMenu.ShopCachedTheme), nameof(ShopMenu.ShopCachedTheme.WindowBorderTexture));
            MethodInfo panelHook = AccessTools.Method(typeof(ShopMenuPatches), nameof(DrawPanel));
            for (int i = 2; i < code.Count; i++)
            {
                if (!code[i].Calls(borderTexture))
                    continue;
                if (code[i - 2].opcode != OpCodes.Ldarg_1 || !code[i - 1].IsLdloc())
                    break;

                var first = new CodeInstruction(OpCodes.Ldarg_0);
                first.MoveLabelsFrom(code[i - 2]);
                first.MoveBlocksFrom(code[i - 2]);
                code.InsertRange(i - 2, new[]
                {
                    first,
                    new CodeInstruction(OpCodes.Ldarg_1),
                    new CodeInstruction(OpCodes.Call, panelHook),
                });
                panelInjected = true;
                break;
            }
            if (!panelInjected)
                ModEntry.Log.Log("Couldn't find the list frame in ShopMenu.draw; the toolbar panel is drawn over the frame.", LogLevel.Warn);
        }
        catch (Exception ex)
        {
            ModEntry.LogErrorOnce("Patching ShopMenu.draw (toolbar panel)", ex);
        }

        try
        {
            FieldInfo hoverText = AccessTools.Field(typeof(ShopMenu), nameof(ShopMenu.hoverText));
            MethodInfo hook = AccessTools.Method(typeof(ShopMenuPatches), nameof(DrawToolbar));

            for (int i = 0; i < code.Count - 1; i++)
            {
                if (code[i].opcode != OpCodes.Ldarg_0 || !code[i + 1].LoadsField(hoverText))
                    continue;

                // Branches to the tooltip pass must now land on the toolbar call.
                var first = new CodeInstruction(OpCodes.Ldarg_0);
                first.MoveLabelsFrom(code[i]);
                first.MoveBlocksFrom(code[i]);
                code.InsertRange(i, new[]
                {
                    first,
                    new CodeInstruction(OpCodes.Ldarg_1),
                    new CodeInstruction(OpCodes.Call, hook),
                });
                toolbarInjected = true;
                return code;
            }

            ModEntry.Log.Log("Couldn't find the tooltip pass in ShopMenu.draw; the toolbar will draw over tooltips.", LogLevel.Warn);
        }
        catch (Exception ex)
        {
            ModEntry.LogErrorOnce("Patching ShopMenu.draw", ex);
        }
        return code;
    }

    /// <summary>
    /// Appends the hotkey hints to the tooltip text of a hovered stock row. The finalizer puts the
    /// vanilla text back, so the hints never outlive the frame.
    /// </summary>
    private static void Draw_Prefix(ShopMenu __instance, out string? __state)
    {
        __state = null;
        try
        {
            if (__instance.hoveredItem is not { } item || HintText.TooltipIgnoresText(item))
                return;

            string hints = HoveredRowHints(__instance);
            if (hints.Length == 0)
                return;

            __state = __instance.hoverText;
            __instance.hoverText = __state + "\n\n" + hints;
        }
        catch (Exception ex)
        {
            ModEntry.LogErrorOnce("Building the hotkey hints", ex);
        }
    }

    /// <summary>The hotkey hints for the stock row whose tooltip is showing, or an empty string when there is none or hints are off.</summary>
    private static string HoveredRowHints(ShopMenu menu) =>
        ModEntry.Config.ShowHotkeyHints
        && Sessions.Get(menu) is not null
        && menu.hoverText is { Length: > 0 }
        && menu.hoveredItem is { } item
        && menu.forSale.Contains(item)
            ? HintText.Build(menu, item)
            : "";

    /// <summary>
    /// Draws the hints in a box of their own, just above the tooltip, for items whose tooltip
    /// ignores added text. Vanilla draws the tooltip afterwards, so it covers the hints if they meet.
    /// </summary>
    private static void DrawSeparateHints(SpriteBatch b, ShopMenu menu)
    {
        if (menu.hoveredItem is not { } item || !HintText.TooltipIgnoresText(item))
            return;
        string hints = HoveredRowHints(menu);
        if (hints.Length == 0)
            return;

        // drawHoverText puts a tooltip 32 px right of and below the cursor, and makes its box the text's height plus 32.
        int height = (int)Game1.smallFont.MeasureString(hints).Y + 32;
        int x = Game1.getOldMouseX() + 32;
        int y = Math.Max(0, Game1.getOldMouseY() + 32 - height);
        IClickableMenu.drawHoverText(b, hints, Game1.smallFont, overrideX: x, overrideY: y);
    }

    /// <summary>Restores the vanilla tooltip text even when vanilla draw threw, then lets that exception continue.</summary>
    private static Exception? Draw_Finalizer(ShopMenu __instance, string? __state, Exception? __exception)
    {
        if (__state is not null)
            __instance.hoverText = __state;
        return __exception;
    }

    /// <summary>
    /// Stands in for draw's IsOutOfStock call: false when Shop Search or a filter left no rows
    /// while the shop still has stock, so vanilla's "out of stock" text is not drawn
    /// (<see cref="DrawToolbar"/> draws "No matching items" then). Otherwise vanilla's answer.
    /// </summary>
    private static bool ShowsOutOfStock(ShopMenu menu)
    {
        try
        {
            if (IsFilteredEmpty(menu))
                return false;
        }
        catch (Exception ex)
        {
            ModEntry.LogErrorOnce("Checking the shop's stock", ex);
        }
        return menu.IsOutOfStock();
    }

    /// <summary>True for a Shopwise shop whose filter left no rows while it still has stock.</summary>
    private static bool IsFilteredEmpty(ShopMenu menu) =>
        menu.forSale.Count == 0 && menu.itemPriceAndStock.Count > 0 && Sessions.Get(menu) is not null;

    /// <summary>"No matching items", where vanilla draws its "out of stock" text and in the same style.</summary>
    private static void DrawNoMatches(SpriteBatch b, ShopMenu menu)
    {
        string text = ModEntry.ModHelper.Translation.Get("list.noMatches");
        SpriteText.drawString(b, text, menu.xPositionOnScreen + menu.width / 2 - SpriteText.getWidthOfString(text) / 2, menu.yPositionOnScreen + menu.height / 2 - 128, 999999, -1, 999999, 1f, 0.88f, junimoText: false, -1, "", menu.VisualTheme?.ItemRowTextColor);
    }

    /// <summary>Draws the toolbar panel just before vanilla draws the list frame over its bottom edge.</summary>
    private static void DrawPanel(ShopMenu menu, SpriteBatch b)
    {
        try
        {
            if (Sessions.Get(menu) is { } session)
                ToolbarRenderer.DrawPanel(b, session, underFrame: true);
        }
        catch (Exception ex)
        {
            ModEntry.LogErrorOnce("Drawing the toolbar panel", ex);
        }
    }

    private static void DrawToolbar(ShopMenu menu, SpriteBatch b)
    {
        try
        {
            if (Sessions.Get(menu) is { } session)
            {
                if (outOfStockReplaced && IsFilteredEmpty(menu))
                    DrawNoMatches(b, menu);
                if (!panelInjected)
                    ToolbarRenderer.DrawPanel(b, session, underFrame: false);
                ToolbarRenderer.Draw(b, session);
                ToolbarRenderer.DrawRowStars(b, session);
                DrawSeparateHints(b, menu);
            }
        }
        catch (Exception ex)
        {
            ModEntry.LogErrorOnce("Drawing the toolbar", ex);
        }
    }

    /// <summary>
    /// Draws the toolbar's tooltip after vanilla's close button, which would cover it, then the
    /// cursor again on top. When the transpiler found no tooltip pass, the toolbar is drawn here too.
    /// </summary>
    private static void Draw_Postfix(ShopMenu __instance, SpriteBatch b)
    {
        try
        {
            if (Sessions.Get(__instance) is not { } session)
                return;

            string? tooltip = ToolbarRenderer.HoverText(session);
            if (toolbarInjected && string.IsNullOrEmpty(tooltip))
                return;

            if (!toolbarInjected)
                DrawToolbar(__instance, b);
            if (!string.IsNullOrEmpty(tooltip))
                IClickableMenu.drawHoverText(b, tooltip, Game1.smallFont);
            __instance.drawMouse(b);
        }
        catch (Exception ex)
        {
            ModEntry.LogErrorOnce("Drawing the toolbar's tooltip", ex);
        }
    }

    /*********
    ** Keyboard
    *********/
    /// <summary>Applies the Shop Search key rules: keyboard keys type instead of acting on the menu, and Esc clears a non-empty search first.</summary>
    private static bool ReceiveKeyPress_Prefix(ShopMenu __instance, Keys key)
    {
        try
        {
            if (Sessions.Get(__instance) is not { } session)
                return true;

            // Vanilla routes keys to an open popup.
            if (__instance.GetChildMenu() is not null)
                return true;

            // The Bulk Purchase key opens the picker for the selected row: the snapped row on a
            // controller, else the hovered row (bag-free rows stay vanilla).
            if (session.Kind == ScreenKind.ItemShop
                && ModEntry.Config.BulkKey.JustPressed()
                && session.TryGetSelectedRow(out ISalable? selected, out Rectangle row)
                && !PurchaseService.IsBagFree(__instance, selected))
            {
                OpenBulkPurchasePicker(__instance, session, selected, row.Center.X, row.Center.Y);
                return false;
            }

            bool isEscape = key == Keys.Escape;
            if (isEscape)
            {
                switch (KeyRules.OnEscape(session.SearchBox.Text))
                {
                    case EscapeOutcome.ClearSearch:
                        session.SetSearch("");
                        return false;
                    default:
                        return true;
                }
            }

            // Typing into Shop Search: a focused box swallows every keyboard key, as vanilla menus
            // with a selected text box do, so E types instead of closing and W/A/S/D don't move the
            // controller cursor. Only real keyboard presses are swallowed: the game maps the
            // controller's B button to the first menu key (E) and the d-pad to the move keys, and
            // those must still work.
            bool typing = ModEntry.Config.TypeAnywhere || session.SearchBox.Selected;
            bool fromKeyboard = Game1.input.GetKeyboardState().IsKeyDown(key);
            if (KeyRules.SwallowKey(typing, fromKeyboard, isEscape))
                return false;

            return true;
        }
        catch (Exception ex)
        {
            ModEntry.LogErrorOnce("Handling a key in the shop", ex);
            return true;
        }
    }

    /*********
    ** Clicks
    *********/
    /// <summary>
    /// Toolbar clicks first, then stock row clicks; everything else (selling, arrows, close) continues to vanilla.
    /// </summary>
    private static bool ReceiveLeftClick_Prefix(ShopMenu __instance, int x, int y)
    {
        // Once Shopwise acts on a click it must never also reach vanilla, even after an error:
        // a purchase may already have charged the player, and vanilla would buy again.
        bool claimed = false;
        try
        {
            if (Sessions.Get(__instance) is not { } session || __instance.GetChildMenu() is not null)
                return true;

            // 1. Toolbar: its controls and the panel around them. Vanilla's close button is drawn on
            // top of the panel's right end, so it keeps its clicks.
            ToolbarBoxes boxes = session.Layout;
            bool onCloseButton = __instance.upperRightCloseButton?.containsPoint(x, y) == true;
            bool onToolbar = boxes.Bar.Contains(x, y) || boxes.Panel?.Contains(x, y) == true;
            if (onToolbar && !onCloseButton)
            {
                claimed = true;
                HandleToolbarClick(__instance, session, boxes, x, y);
                return false;
            }

            // A click anywhere else takes focus out of Shop Search (type-anywhere off only).
            session.BlurSearch();

            // 2. Stock rows. The row's Favourite star toggles and never buys.
            if (TryGetRowItem(__instance, x, y, out ISalable? item))
            {
                if (IsOnRowStar(__instance, x, y))
                {
                    claimed = true;
                    Game1.playSound("smallSelect");
                    session.ToggleFavourite(item);
                    return false;
                }
                return session.Kind == ScreenKind.FurnitureStorage
                    ? HandleStorageRowClick(__instance, session, item, rightButton: false, x, y, ref claimed)
                    : HandleRowClick(__instance, session, item, rightButton: false, x, y, ref claimed);
            }

            // 3. Everything else: vanilla.
            return true;
        }
        catch (Exception ex)
        {
            ModEntry.LogErrorOnce("Handling a click in the shop", ex);
            return !claimed;
        }
    }

    /// <summary>Stock row right-clicks; everything else (selling from the bag) continues to vanilla.</summary>
    private static bool ReceiveRightClick_Prefix(ShopMenu __instance, int x, int y)
    {
        // As for left clicks: a claimed click never falls back to vanilla.
        bool claimed = false;
        try
        {
            if (Sessions.Get(__instance) is not { } session || __instance.GetChildMenu() is not null)
                return true;

            if (TryGetRowItem(__instance, x, y, out ISalable? item))
                return session.Kind == ScreenKind.FurnitureStorage
                    ? HandleStorageRowClick(__instance, session, item, rightButton: true, x, y, ref claimed)
                    : HandleRowClick(__instance, session, item, rightButton: true, x, y, ref claimed);

            return true;
        }
        catch (Exception ex)
        {
            ModEntry.LogErrorOnce("Handling a right-click in the shop", ex);
            return !claimed;
        }
    }

    /// <summary>
    /// The stock item under the point, found the way vanilla finds a clicked row. False while the
    /// shop's safety timer runs, as vanilla ignores row clicks then.
    /// </summary>
    private static bool TryGetRowItem(ShopMenu menu, int x, int y, [NotNullWhen(true)] out ISalable? item)
    {
        item = null;
        if (menu.safetyTimer > 0)
            return false;

        for (int k = 0; k < menu.forSaleButtons.Count; k++)
        {
            int index = menu.currentItemIndex + k;
            if (index < menu.forSale.Count && menu.forSaleButtons[k].containsPoint(x, y))
            {
                item = menu.forSale[index];
                return item is not null;
            }
        }
        return false;
    }

    /// <summary>True when the point is on the Favourite star of the row under it.</summary>
    private static bool IsOnRowStar(ShopMenu menu, int x, int y)
    {
        foreach (ClickableComponent button in menu.forSaleButtons)
        {
            if (button.containsPoint(x, y))
                return ToolbarRenderer.RowStarBounds(button.bounds).Contains(x, y);
        }
        return false;
    }

    /// <summary>
    /// Acts on a click on a stock row. Returns the prefix result: true lets vanilla handle the click.
    /// The Favourite toggle works on every row; buying a Bag-free Purchase (and opening the picker
    /// for one) keeps the full vanilla click behaviour. Sets <paramref name="claimed"/> before
    /// Shopwise acts, so an error afterwards never hands the click to vanilla.
    /// </summary>
    private static bool HandleRowClick(ShopMenu menu, ShopSession session, ISalable item, bool rightButton, int x, int y, ref bool claimed)
    {
        ModConfig config = ModEntry.Config;
        IInputHelper input = ModEntry.ModHelper.Input;
        var mods = new Modifiers(
            Shift: input.IsDown(SButton.LeftShift) || input.IsDown(SButton.RightShift),
            Ctrl: input.IsDown(SButton.LeftControl) || input.IsDown(SButton.RightControl),
            FavouriteHeld: input.IsDown(config.FavouriteModifier));

        Intent intent = ClickIntentResolver.Resolve(rightButton, mods, config.LeftClick(), config.RightClick());
        if ((intent is BuyIntent or OpenPickerIntent) && PurchaseService.IsBagFree(menu, item))
            return true;

        claimed = true;
        switch (intent)
        {
            case BuyIntent buy:
                PurchaseService.BuyOrConfirm(menu, item, buy.Count, x, y);
                break;

            case OpenPickerIntent:
                OpenBulkPurchasePicker(menu, session, item, x, y);
                break;

            case ToggleFavouriteIntent:
                Game1.playSound("smallSelect");
                session.ToggleFavourite(item);
                break;
        }
        return false;
    }

    /// <summary>
    /// Acts on a click on a Furniture Storage row. Either button takes the item through vanilla's own
    /// click code, whatever the shop click actions are set to. Returns the prefix result, and sets
    /// <paramref name="claimed"/>, as <see cref="HandleRowClick"/> does.
    /// </summary>
    private static bool HandleStorageRowClick(ShopMenu menu, ShopSession session, ISalable item, bool rightButton, int x, int y, ref bool claimed)
    {
        IInputHelper input = ModEntry.ModHelper.Input;
        if (!rightButton && input.IsDown(ModEntry.Config.FavouriteModifier))
        {
            claimed = true;
            Game1.playSound("smallSelect");
            session.ToggleFavourite(item);
            return false;
        }

        // Something is on the cursor already: vanilla knows what to do with it.
        if (menu.heldItem is not null)
            return true;

        // Not item.CanBuyItem: with a full bag it shows the game's own message as well.
        if (LimitsReader.Read(menu, item).FitInBag < 1)
        {
            claimed = true;
            PurchaseService.RefuseBagFull();
            return false;
        }

        // Vanilla's Shift+click works out an amount from the player's gold, so with 0g it refuses
        // even a free item. Its right-click always takes one.
        if (!rightButton && (input.IsDown(SButton.LeftShift) || input.IsDown(SButton.RightShift)))
        {
            claimed = true;
            menu.receiveRightClick(x, y);
            return false;
        }
        return true;
    }

    /// <summary>
    /// Opens the Bulk Purchase amount picker on the clicked row, as a child menu of the shop. An
    /// item that can only be bought one at a time (one per stack, or one left) gets no picker,
    /// since its amount could never change: it is bought like a plain click instead.
    /// </summary>
    private static void OpenBulkPurchasePicker(ShopMenu menu, ShopSession session, ISalable item, int x, int y)
    {
        if (!menu.itemPriceAndStock.ContainsKey(item))
            return;

        if (PurchaseLimits.OnlyOneAtATime(LimitsReader.Read(menu, item)))
        {
            PurchaseService.BuyOrConfirm(menu, item, 1, x, y);
            return;
        }

        Rectangle row = new(x, y, 0, 0);
        foreach (ClickableComponent button in menu.forSaleButtons)
        {
            if (button.containsPoint(x, y))
            {
                row = button.bounds;
                break;
            }
        }

        // The picker owns the keyboard while it is open: Shop Search lets go of it now, not next tick.
        session.SearchBox.Selected = false;
        Game1.playSound("shwip");
        menu.hoverText = "";
        menu.hoveredItem = null;
        menu.SetChildMenu(new AmountPickerMenu(menu, item, row, x, y));
    }

    private static void HandleToolbarClick(ShopMenu menu, ShopSession session, ToolbarBoxes boxes, int x, int y)
    {
        if (boxes.Search.Contains(x, y))
        {
            // On a controller (the A button on the Search box) the on-screen keyboard opens too.
            if (ShopSession.UsingGamepad)
                session.OpenOnScreenKeyboard();
            else
                session.FocusSearch();
        }
        else if (boxes.Sort.Contains(x, y))
        {
            OpenSortDropDown(menu, session, boxes.Sort);
        }
        else if (boxes.Category is { } category && category.Contains(x, y))
        {
            OpenCategoryDropDown(menu, session, category);
        }
        else if (boxes.Star.Contains(x, y))
        {
            Game1.playSound("smallSelect");
            session.ToggleFavouritesFilter();
        }
        // A click in a gap between controls, or on the panel around them, does nothing.
    }

    private static void OpenSortDropDown(ShopMenu menu, ShopSession session, Box anchor)
    {
        List<SortMode> modes = ControllerRules.SortModes(session.Kind).ToList();
        string[] labels = modes.Select(ToolbarRenderer.SortLabel).ToArray();
        int selected = modes.IndexOf(session.Query.Sort);
        OpenDropDown(menu, anchor, labels, selected, row => session.SetSort(modes[row]));
    }

    private static void OpenCategoryDropDown(ShopMenu menu, ShopSession session, Box anchor)
    {
        IReadOnlyList<string> keys = session.CategoriesPresent;
        var labels = new List<string>(keys.Count + 1) { ModEntry.ModHelper.Translation.Get("category.all") };
        labels.AddRange(keys.Select(ToolbarRenderer.CategoryLabel));

        // A Category that sold out while chosen has no row (-1): nothing is highlighted then.
        OpenDropDown(menu, anchor, labels, session.CategoryChoice, row => session.SetCategory(row == 0 ? null : keys[row - 1]));
    }

    private static void OpenDropDown(ShopMenu menu, Box anchor, IReadOnlyList<string> labels, int selected, Action<int> onPick)
    {
        Game1.playSound("shwip");
        menu.hoverText = "";
        menu.hoveredItem = null;
        menu.SetChildMenu(new DropDownMenu(anchor, labels, selected, onPick));
    }
}
