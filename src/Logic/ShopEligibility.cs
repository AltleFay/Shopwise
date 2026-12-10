using System;
using System.Collections.Generic;

namespace Shopwise.Logic;

/// <summary>Decides whether Shopwise should add its toolbar to a shop menu.</summary>
public static class ShopEligibility
{
    private static readonly HashSet<string> ExcludedIds = new(StringComparer.Ordinal)
    {
        "Dresser",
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

    /// <summary>True for a plain Item Shop that Shopwise can safely extend.</summary>
    public static bool IsEligible(string? shopId, bool isStorageShop, int tabCount, bool readOnly)
    {
        if (isStorageShop || tabCount > 0 || readOnly)
            return false;
        return shopId is null || !ExcludedIds.Contains(shopId);
    }
}
