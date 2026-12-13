using System;
using System.Collections.Generic;

namespace Shopwise.Logic;

/// <summary>What Shopwise treats a shop menu as. None: the menu stays vanilla.</summary>
public enum ScreenKind { None, ItemShop, FurnitureStorage }

/// <summary>Decides whether Shopwise should add its toolbar to a shop menu, and under which rules.</summary>
public static class ShopEligibility
{
    private const string DresserId = "Dresser";

    /// <summary>Furniture Framework opens its storage furniture under this prefix plus the furniture's item ID.</summary>
    private const string FrameworkStoragePrefix = "FF/";

    private static readonly HashSet<string> ExcludedIds = new(StringComparer.Ordinal)
    {
        "Catalogue",
        "ReturnedDonations",
        "FishTank",
        "Furniture Catalogue",
        "JunimoFurnitureCatalogue",
        "WizardFurnitureCatalogue",
        "RetroFurnitureCatalogue",
        "TrashFurnitureCatalogue",
        "JojaFurnitureCatalogue",
    };

    /// <summary>
    /// ItemShop for a plain shop that Shopwise can safely extend, FurnitureStorage for the Dresser
    /// and modded storage furniture while <paramref name="storageToolbar"/> is on, else None.
    /// </summary>
    public static ScreenKind Classify(string? shopId, bool isStorageShop, int tabCount, bool readOnly, bool storageToolbar)
    {
        if (readOnly)
            return ScreenKind.None;
        if (isStorageShop)
            return storageToolbar && IsFurnitureStorageId(shopId) ? ScreenKind.FurnitureStorage : ScreenKind.None;
        if (tabCount > 0 || (shopId is not null && ExcludedIds.Contains(shopId)))
            return ScreenKind.None;
        return ScreenKind.ItemShop;
    }

    private static bool IsFurnitureStorageId(string? shopId) =>
        shopId is not null && (shopId == DresserId || shopId.StartsWith(FrameworkStoragePrefix, StringComparison.Ordinal));
}
