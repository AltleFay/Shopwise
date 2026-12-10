using System;
using System.Collections.Generic;
using Shopwise.Logic;
using StardewValley;
using StardewValley.Menus;

namespace Shopwise.Game;

/// <summary>Reads the game state that caps a purchase into a <see cref="LimitInput"/>.</summary>
internal static class LimitsReader
{
    /// <summary>Trade items per unit when the shop data doesn't say, as in vanilla's tryToPurchaseItem.</summary>
    private const int DefaultTradeItemCount = 5;

    private const string QiGemId = "(O)858";
    private const string GoldenWalnutId = "(O)73";

    /// <summary>The limits for buying <paramref name="item"/> from <paramref name="menu"/>. The item must be in the menu's stock.</summary>
    public static LimitInput Read(ShopMenu menu, ISalable item)
    {
        ItemStockInformation stock = menu.itemPriceAndStock[item];
        ISalable instance = item.GetSalableInstance();
        int maxStack = instance.maximumStackSize();

        // One purchase unit is item.Stack items (shop data OverrideStackSize), as vanilla's tryToPurchaseItem counts it.
        int unitStack = Math.Max(1, item.Stack);
        int fitInBag = BagFit.HowManyFit(ReadBagSlots(instance), maxStack) / unitStack;

        int tradePerUnit = 0;
        int tradeHeld = 0;
        if (stock.TradeItem != null)
        {
            tradePerUnit = stock.TradeItemCount ?? DefaultTradeItemCount;
            tradeHeld = CountTradeItem(stock.TradeItem);
        }

        return new LimitInput(
            FitInBag: fitInBag,
            Gold: ShopMenu.getPlayerCurrencyAmount(Game1.player, menu.currency),
            UnitPrice: stock.Price,
            TradeHeld: tradeHeld,
            TradePerUnit: tradePerUnit,
            Stock: stock.Stock,
            MaxStack: maxStack);
    }

    /// <summary>
    /// How many of a trade item the player holds, counted as <c>ShopMenu.HasTradeItem</c> counts it:
    /// Qi Gems and Golden Walnuts from their counters, anything else from the bag.
    /// </summary>
    public static int CountTradeItem(string itemId)
    {
        string qualified = ItemRegistry.QualifyItemId(itemId);
        return qualified switch
        {
            QiGemId => Game1.player.QiGems,
            GoldenWalnutId => Game1.netWorldState.Value.GoldenWalnuts,
            _ => Game1.player.Items.CountId(itemId),
        };
    }

    /// <summary>The bag slots the purchase can use: the first MaxItems slots, matched the way Farmer.addItemToInventory merges stacks.</summary>
    private static List<SlotInfo> ReadBagSlots(ISalable instance)
    {
        var items = Game1.player.Items;
        int count = Math.Min(Game1.player.MaxItems, items.Count);
        var slots = new List<SlotInfo>(count);
        for (int i = 0; i < count; i++)
        {
            Item? slot = items[i];
            slots.Add(slot is null
                ? new SlotInfo(Empty: true, SameItem: false, Stack: 0)
                : new SlotInfo(Empty: false, SameItem: instance.canStackWith(slot), Stack: slot.Stack));
        }
        return slots;
    }
}
