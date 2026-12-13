using System;
using Shopwise.Logic;
using Shopwise.UI;
using StardewValley;
using StardewValley.Menus;

namespace Shopwise.Game;

/// <summary>
/// Buys from an Item Shop straight into the bag. The vanilla purchase code runs (charging, trade
/// items, stock, purchase actions); this only decides how many, and moves the bought item from the
/// cursor into the bag.
/// </summary>
internal static class PurchaseService
{
    private const string ClintUpgradeShopId = "ClintUpgrade";
    private const string StardropId = "(O)434";

    /// <summary>The currency IDs (ShopMenu.currency) with a translated name: star tokens, Qi Coins, Qi Gems.</summary>
    private static readonly int[] NamedCurrencies = { 1, 2, 4 };

    /// <summary>
    /// True for a Bag-free Purchase, which keeps the full vanilla click behaviour: every row that
    /// vanilla doesn't deliver to the bag. That is a recipe, one of Clint's tool upgrades, one of
    /// Marlon's recovered items, a Stardrop (eaten on purchase), any item the game receives
    /// without bag space (Farmer.GetItemReceiveBehavior: Golden Walnuts, Qi Gems, special items...),
    /// and any ISalable that is not an Item, such as a movie theater concession (MovieConcession
    /// returns true from actionWhenPurchased, so vanilla never puts it on the cursor or in the bag).
    /// </summary>
    public static bool IsBagFree(ShopMenu menu, ISalable item)
    {
        if (item.IsRecipe || menu.ShopId == ClintUpgradeShopId)
            return true;
        if (item is not Item real)
            return true;
        if (real.isLostItem || real.QualifiedItemId == StardropId)
            return true;

        Game1.player.GetItemReceiveBehavior(real, out bool needsInventorySpace, out _);
        return !needsInventorySpace;
    }

    /// <summary>
    /// The Big Purchase settings for this shop. The gold floor applies to gold only; a shop with
    /// another currency uses the share rule alone, as trade items do.
    /// </summary>
    public static ConfirmSettings ConfirmSettingsFor(ShopMenu menu)
    {
        ConfirmSettings settings = ModEntry.Config.ToConfirmSettings();
        return menu.currency == 0 ? settings : settings with { GoldFloor = 0 };
    }

    /// <summary>
    /// Buys up to <paramref name="count"/> units of <paramref name="item"/> into the bag. The count is
    /// capped by <see cref="PurchaseLimits"/>; with room for none the purchase is refused and nothing
    /// is charged. <paramref name="x"/> and <paramref name="y"/> are the click position, passed on to vanilla.
    /// </summary>
    public static void Buy(ShopMenu menu, ISalable item, int count, int x, int y)
    {
        if (count <= 0 || !menu.itemPriceAndStock.ContainsKey(item) || !CanPurchase(menu, item))
            return;

        // Vanilla's purchase puts the bought item in heldItem, so anything still there must go first.
        StowHeldItem(menu);

        LimitInput limits = LimitsReader.Read(menu, item);
        (int max, LimitReason reason) = PurchaseLimits.Compute(limits);
        int units = Math.Min(count, max);
        if (units <= 0)
        {
            Refuse(reason, limits.UnitPrice);
            return;
        }

        try
        {
            bool soldOut = ModEntry.ModHelper.Reflection
                .GetMethod(menu, "tryToPurchaseItem")
                .Invoke<bool>(item, null, units, x, y);

            if (soldOut)
            {
                // As vanilla's receiveLeftClick does when tryToPurchaseItem returns true.
                menu.itemPriceAndStock.Remove(item);
                menu.forSale.Remove(item);
            }
        }
        finally
        {
            // Runs even when something after the charge threw (another mod's onPurchase, a purchase
            // action), so the bought item never stays on the cursor. If the purchase closed the shop,
            // leave the menu alone, heldItem included: vanilla drops it too, so Shopwise never
            // creates an item vanilla wouldn't.
            if (Game1.activeClickableMenu == menu)
                StowHeldItem(menu);
        }

        if (Game1.activeClickableMenu != menu)
            return;

        if (Sessions.Get(menu) is { } session)
            session.Refresh(keepScroll: true);
    }

    /// <summary>
    /// A click buy: asks first when the purchase is a Big Purchase, otherwise buys at once.
    /// The question uses the count the purchase will really take.
    /// </summary>
    public static void BuyOrConfirm(ShopMenu menu, ISalable item, int count, int x, int y)
    {
        if (count <= 0 || !menu.itemPriceAndStock.TryGetValue(item, out ItemStockInformation? stock) || !CanPurchase(menu, item))
            return;

        LimitInput limits = LimitsReader.Read(menu, item);
        int units = Math.Min(count, PurchaseLimits.Compute(limits).Max);
        if (units <= 0)
        {
            Buy(menu, item, count, x, y); // refuses with the right message
            return;
        }

        int goldTotal = Total(limits.UnitPrice, units);
        int tradeTotal = Total(limits.TradePerUnit, units);
        if (!BigPurchaseRule.NeedsConfirm(goldTotal, limits.Gold, tradeTotal, limits.TradeHeld, ConfirmSettingsFor(menu)))
        {
            Buy(menu, item, units, x, y);
            return;
        }

        string message = ModEntry.ModHelper.Translation.Get("confirm.dialog", new
        {
            n = Utility.getNumberWithCommas(units * Math.Max(1, item.Stack)),
            item = item.DisplayName,
            total = FormatTotal(menu.currency, goldTotal, tradeTotal, stock.TradeItem),
        });

        menu.hoverText = "";
        menu.hoveredItem = null;
        menu.SetChildMenu(new ConfirmDialog(item, message, () => Buy(menu, item, units, x, y)));
    }

    /// <summary>
    /// The total of a purchase for the player to read: "{gold}g", "{n} {trade item}", or both,
    /// with thousands separators. A shop with another currency names that currency instead of gold.
    /// </summary>
    public static string FormatTotal(int currency, int goldTotal, int tradeTotal, string? tradeItemId)
    {
        string? money = goldTotal > 0 ? FormatMoney(currency, goldTotal) : null;
        string? trade = tradeTotal > 0 && tradeItemId != null
            ? I18n("total.trade", new { n = Utility.getNumberWithCommas(tradeTotal), item = ItemRegistry.GetDataOrErrorItem(tradeItemId).DisplayName })
            : null;

        return (money, trade) switch
        {
            (not null, not null) => I18n("total.both", new { gold = money, trade }),
            (not null, null) => money,
            (null, not null) => trade,
            _ => FormatMoney(currency, 0),
        };
    }

    /// <summary>Units times a per-unit amount, capped at int.MaxValue.</summary>
    public static int Total(int perUnit, int units) =>
        (int)Math.Clamp((long)perUnit * units, 0L, int.MaxValue);

    /// <summary>Whether the currency has a translated name ("currency.N"); gold (0) always does.</summary>
    public static bool HasCurrencyName(int currency) => currency == 0 || Array.IndexOf(NamedCurrencies, currency) >= 0;

    /// <summary>
    /// An amount of the shop's currency: "{gold}g", "{n} {currency}", or the bare number for a
    /// currency with no name. The number gets thousands separators (Utility.getNumberWithCommas).
    /// </summary>
    private static string FormatMoney(int currency, int amount)
    {
        string number = Utility.getNumberWithCommas(amount);
        if (currency == 0)
            return I18n("total.gold", new { gold = number });
        if (Array.IndexOf(NamedCurrencies, currency) >= 0)
            return I18n("total.currency", new { n = number, currency = I18n("currency." + currency) });
        return number;
    }

    /// <summary>The shop's own purchase gate (canPurchaseCheck), which vanilla checks before buying a row.</summary>
    private static bool CanPurchase(ShopMenu menu, ISalable item)
    {
        if (menu.canPurchaseCheck is null)
            return true;
        int index = menu.forSale.IndexOf(item);
        return index >= 0 && menu.canPurchaseCheck(index);
    }

    /// <summary>Refuses a purchase with room for none: "Inventory full" when the bag is the limit, else vanilla's refusal.</summary>
    private static void Refuse(LimitReason reason, int unitPrice)
    {
        if (reason == LimitReason.BagFull)
        {
            RefuseBagFull();
            return;
        }

        // As vanilla does when a row click can't buy any.
        if (unitPrice > 0)
            Game1.dayTimeMoneyBox.moneyShakeTimer = 1000;
        Game1.playSound("cancel");
    }

    /// <summary>Tells the player the bag has no room.</summary>
    public static void RefuseBagFull()
    {
        Game1.addHUDMessage(new HUDMessage(I18n("message.inventoryFull"), HUDMessage.error_type));
        Game1.playSound("cancel");
    }

    /// <summary>Moves the item on the shop's cursor into the bag, dropping whatever doesn't fit. Never leaves it on the cursor.</summary>
    private static void StowHeldItem(ShopMenu menu)
    {
        if (menu.heldItem is not Item held)
            return;

        menu.heldItem = null;
        // addItemToInventoryBool is false when only part fitted; held then keeps the rest.
        if (!Game1.player.addItemToInventoryBool(held))
            Utility.CollectOrDrop(held);
    }

    private static string I18n(string key) => ModEntry.ModHelper.Translation.Get(key);

    private static string I18n(string key, object tokens) => ModEntry.ModHelper.Translation.Get(key, tokens);
}
