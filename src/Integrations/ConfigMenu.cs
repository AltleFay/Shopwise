using System;
using Shopwise.Logic;
using StardewModdingAPI;

namespace Shopwise.Integrations;

/// <summary>Registers the Shopwise options in Generic Mod Config Menu, when it is installed.</summary>
internal static class ConfigMenu
{
    public static void Register(IModHelper helper, IManifest manifest, Func<ModConfig> get, Action<ModConfig> set)
    {
        var gmcm = helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm is null)
            return;

        var i18n = helper.Translation;
        string T(string key) => i18n.Get(key);
        Func<string> L(string key) => () => i18n.Get(key);

        gmcm.Register(manifest,
            reset: () => set(new ModConfig()),
            save: () => helper.WriteConfig(get()));

        gmcm.AddSectionTitle(manifest, L("config.section.search"));
        gmcm.AddBoolOption(manifest, () => get().TypeAnywhere, v => get().TypeAnywhere = v,
            L("config.typeAnywhere.name"), L("config.typeAnywhere.tooltip"));

        gmcm.AddSectionTitle(manifest, L("config.section.clicks"));
        AddClickAction(gmcm, manifest, "leftClickAction", () => get().LeftClick(), v => get().LeftClickAction = v, T);
        AddClickAction(gmcm, manifest, "rightClickAction", () => get().RightClick(), v => get().RightClickAction = v, T);
        gmcm.AddKeybind(manifest, () => get().FavouriteModifier, v => get().FavouriteModifier = v,
            L("config.favouriteModifier.name"), L("config.favouriteModifier.tooltip"));
        gmcm.AddKeybindList(manifest, () => get().BulkKey, v => get().BulkKey = v,
            L("config.bulkKey.name"), L("config.bulkKey.tooltip"));
        gmcm.AddBoolOption(manifest, () => get().ShowHotkeyHints, v => get().ShowHotkeyHints = v,
            L("config.showHotkeyHints.name"), L("config.showHotkeyHints.tooltip"));

        gmcm.AddSectionTitle(manifest, L("config.section.bigPurchase"));
        gmcm.AddBoolOption(manifest, () => get().ConfirmBigPurchases, v => get().ConfirmBigPurchases = v,
            L("config.confirmBigPurchases.name"), L("config.confirmBigPurchases.tooltip"));
        gmcm.AddNumberOption(manifest, () => get().ConfirmSharePercent, v => get().ConfirmSharePercent = v,
            L("config.confirmSharePercent.name"), L("config.confirmSharePercent.tooltip"), min: 1, max: 100);
        gmcm.AddNumberOption(manifest, () => get().ConfirmGoldFloor, v => get().ConfirmGoldFloor = v,
            L("config.confirmGoldFloor.name"), L("config.confirmGoldFloor.tooltip"), min: 0, max: 1_000_000, interval: 100);

        gmcm.AddSectionTitle(manifest, L("config.section.storage"));
        gmcm.AddBoolOption(manifest, () => get().StorageToolbar, v => get().StorageToolbar = v,
            L("config.storageToolbar.name"), L("config.storageToolbar.tooltip"));

        gmcm.AddSectionTitle(manifest, L("config.section.controller"));
        AddButton(gmcm, manifest, "controllerFavourite", () => get().ControllerFavourite, v => get().ControllerFavourite = v, T);
        AddButton(gmcm, manifest, "controllerSearch", () => get().ControllerSearch, v => get().ControllerSearch = v, T);
        AddButton(gmcm, manifest, "controllerCategoryPrev", () => get().ControllerCategoryPrev, v => get().ControllerCategoryPrev = v, T);
        AddButton(gmcm, manifest, "controllerCategoryNext", () => get().ControllerCategoryNext, v => get().ControllerCategoryNext = v, T);
        AddButton(gmcm, manifest, "controllerSortNext", () => get().ControllerSortNext, v => get().ControllerSortNext = v, T);
        AddButton(gmcm, manifest, "controllerFavouritesFilter", () => get().ControllerFavouritesFilter, v => get().ControllerFavouritesFilter = v, T);
    }

    private static void AddClickAction(IGenericModConfigMenuApi gmcm, IManifest manifest, string property,
        Func<ClickAction> getValue, Action<string> setValue, Func<string, string> t)
    {
        gmcm.AddTextOption(manifest,
            getValue: () => getValue().ToString(),
            setValue: setValue,
            name: () => t($"config.{property}.name"),
            tooltip: () => t($"config.{property}.tooltip"),
            allowedValues: Enum.GetNames<ClickAction>(),
            formatAllowedValue: v => t($"config.clickAction.{v}"));
    }

    private static void AddButton(IGenericModConfigMenuApi gmcm, IManifest manifest, string property,
        Func<SButton> getValue, Action<SButton> setValue, Func<string, string> t)
    {
        gmcm.AddKeybind(manifest, getValue, setValue,
            () => t($"config.{property}.name"), () => t($"config.{property}.tooltip"));
    }
}
