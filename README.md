# Shopwise

A [SMAPI](https://smapi.io) mod for Stardew Valley 1.6. It makes shops faster to use. You can search, filter by category, sort, star favourite items and buy any amount at once, and the vanilla look stays.

## Features

- A toolbar panel sits on top of the shop list with a search box, a Sort drop-down, a Category drop-down and a star button for favourites. The panel uses each shop's own frame, so it matches Pierre's, JojaMart's, Qi's and the rest, and the controls are the game's own text box and drop-downs. When the screen has no room above the list, the controls sit across the frame's top edge instead, and all four rows stay visible.
- Search starts as soon as you type in a shop. You don't have to click the box first. It matches the item name shown on screen, ignoring case, in whatever language the game uses. `Esc` clears the search, and a second `Esc` closes the shop.
- Sort by Default (the shop's own order), Name A-Z, Price low to high or Price high to low. The sort is remembered for each shop, per save.
- The Category drop-down lists only the categories the current shop sells. Seeds are split into Crop Seeds, Tree Saplings and Flower Seeds. It resets to All each time you open a shop.
- Search, Category and the favourites star all narrow the list together.
- Favourites are stars: hover a row and click the star at its right edge, or hold `Left Alt` and click the row. A favourite belongs to the item, so it is starred in every shop that sells it. Each player has their own list, saved per save file. The star button in the toolbar shows only favourites.
- Bulk buying: Shift+click buys 5, Ctrl+Shift+click buys 25, and right-click opens an amount picker where you type a number, use the mouse wheel (Shift for steps of 10), or press Max. The picker shows a live total and the most you can buy, with the reason, such as `Max 19 · limited by bag space` or `Max 12 · limited by your gold`. Items you can only buy one at a time skip the picker.
- Bought items go straight into your backpack. They never end up on the cursor.
- If nothing fits in your bag, the purchase is refused with "Inventory full" and nothing is charged.
- Big Purchase confirm: if one purchase costs at least 25% of your gold and at least 500g (or 25% of the trade items you hold), the shop asks you to confirm first. Separate purchases are never added together. You can change the share and the floor, or turn it off.
- Item tooltips can end with short hotkey hints for the current controls. They are off by default; turn them on in the config.
- Controller support, including the search keyboard, the drop-downs, the picker and the confirm dialog. It is untested, since I don't own a controller; please report anything that doesn't work.
- Recipes, Clint's tool upgrades and Marlon's item recovery work as in vanilla. Selling is untouched.
- Dressers and modded storage furniture made with Furniture Framework, such as Armory Cabinet, get the toolbar too, with search, sort and the favourites star. The tabs on the left stay and show their names when you point at them. You can sort by what you put away last, and searching for a ring also finds combined rings that contain it. Favourites are shared with shops.

## Install

1. Install [SMAPI](https://smapi.io) 4.0 or later.
2. Unzip the mod into `Stardew Valley/Mods`.
3. Optional: install [Generic Mod Config Menu](https://www.nexusmods.com/stardewvalley/mods/5098) to change settings in-game.

## Controls

Defaults. The click actions and the keys can be changed in the settings.

| Action | Mouse and keyboard | Controller |
|---|---|---|
| Buy 1 | Left-click | `A` |
| Buy 5 | Shift + left-click | none, use the picker |
| Buy 25 | Ctrl + Shift + left-click | none, use the picker |
| Choose an amount | Right-click | `X` |
| Toggle favourite | Left Alt + left-click, or the star on the row | `Y` |
| Open the picker with a key | `BulkKey` (unbound by default), while hovering a row | the same setting, if bound to a controller button |
| Search | Just type, or click the box | `Back`, or `A` on the search box |
| Clear search, then close the shop | `Esc`, then `Esc` again | `B` closes the shop |
| Previous or next category (tab in storage) | Click the Category drop-down, or the tab | `LB` and `RB` |
| Take an item from storage | Left-click or right-click | `A` or `X` |
| Next sort order | Click the Sort drop-down | Right stick click |
| Favourites only | Click the star button | Left stick click |
| Move to the toolbar | Mouse | D-pad up from the top row |
| Picker: change the amount | Type digits, wheel for 1, Shift + wheel for 10 | D-pad left and right for 1, `LB` and `RB` for 10 |
| Picker: buy, then confirm a Big Purchase | `Enter` or the Buy button, then again | `A`, then `A` |
| Picker or dialog: cancel | `Esc`, or click outside | `B` |

On a controller there are no buttons for buying 5 or 25. Open the picker with `X` and choose any amount.

## Settings

With Generic Mod Config Menu you can change all of these in-game. They also live in `config.json`, which the mod creates on first launch.

| Setting | Default | What it does |
|---|---|---|
| `TypeAnywhere` | `true` | Typing in a shop goes into search without clicking the box. When off, click the box to type, and `E` closes the shop as in vanilla. |
| `LeftClickAction` | `Buy1` | What a plain left-click on an item does: `Buy1`, `BulkPicker`, `ToggleFavourite` or `Nothing`. |
| `RightClickAction` | `BulkPicker` | What a right-click on an item does. Same choices. |
| `FavouriteModifier` | `LeftAlt` | Hold this key while clicking an item to favourite it. |
| `BulkKey` | unbound | Press this key while hovering an item to open the amount picker. |
| `ShowHotkeyHints` | `false` | Add the click shortcuts to item tooltips. |
| `ConfirmBigPurchases` | `true` | Ask before a Big Purchase. |
| `ConfirmSharePercent` | `25` | A purchase counts as big when it costs at least this percent of the gold or trade items you hold. |
| `ConfirmGoldFloor` | `500` | Gold purchases below this amount never ask. |
| `StorageToolbar` | `true` | Show the toolbar on dressers and modded storage furniture. |
| `ControllerFavourite` | `ControllerY` | Controller button that toggles a favourite. |
| `ControllerSearch` | `ControllerBack` | Controller button that opens the search keyboard. |
| `ControllerCategoryPrev` | `LeftShoulder` | Previous category, or previous tab in storage. |
| `ControllerCategoryNext` | `RightShoulder` | Next category, or next tab in storage. |
| `ControllerSortNext` | `RightStick` | Next sort order. |
| `ControllerFavouritesFilter` | `LeftStick` | Toggle the favourites-only filter. |

## Compatibility

- Made for Stardew Valley 1.6.15 and SMAPI 4.x. Tested on Linux with mouse and keyboard, alongside SVE, Ridgeside Village and a large mod list. Controller support and co-op are not tested yet.
- Not compatible with Compact Searchable Shop Menu or Better Shop Menu. They rewrite the same screen. Install only one of them.
- Selling stays vanilla. The new controls act on the shop's stock, never on your inventory.
- The animal shop, the building screens, catalogues (Happy Home Designer owns those), fish tanks and returned museum donations are left alone.
- Every purchase runs through the game's own purchase code, so stock sync, trade items and other mods that react to purchases keep working. Shopwise extends the vanilla shop screen instead of replacing it, so shop themes keep their look.
- Shopwise only shows facts you could already see in a vanilla menu. It never shows owned counts, sell prices or gift tastes.
- English only for now. The settings menu and every message live in `i18n/default.json`.
- Generic Mod Config Menu is optional.

## Translations

To add your language, copy `i18n/default.json`, translate the text (keep the `{{...}}` parts as they are), and send it to me in a Nexus comment or post. I'll add it with credit.

## Ideas

Have an idea for the mod? Post it in the Posts tab on the [Nexus page](https://www.nexusmods.com/stardewvalley/mods/56745).

## Building from source

You need the .NET 6 SDK or later, and the game installed.

```sh
cd src
dotnet build -c Release   # builds and copies the mod into your Mods folder
```

[Pathoschild.Stardew.ModBuildConfig](https://www.nuget.org/packages/Pathoschild.Stardew.ModBuildConfig) finds the game folder on its own.

## AI use

I designed this mod: what it does, how it looks and how it behaves. The code and this README were written with Claude, an AI by Anthropic. I test it in game before each release.

## License

MIT. See `LICENSE`.
