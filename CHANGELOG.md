# Changelog

## 1.1.1

- On a controller with snappy menus off, the favourite button now stars the item under the cursor when the zoom level and the UI scale differ. It used to star another row or do nothing.

## 1.1.0

- The toolbar now works on dressers and on modded storage furniture made with Furniture Framework, such as Armory Cabinet. It has search, sort and the favourites star, and the tabs on the left stay. You can turn it off in the settings.
- Storage can be sorted by what you put away last.
- Pointing at a dresser tab shows its name.
- In storage, searching for a ring also finds combined rings that contain it. Each combination of rings has its own favourite star.
- A full bag shows "Inventory full" when you take an item from storage.
- Shift+click takes an item from storage even when you have no gold.
- An unknown click action in `config.json` now falls back to the default, so it no longer stops the mod from loading.
- The close button no longer covers the "Show favourites only" tooltip.

## 1.0.0 (first release)

- Toolbar panel on top of every item shop list, drawn in the shop's own frame: a search box, Sort and Category drop-downs and a favourites star.
- Search starts as soon as you type. It matches the item names on screen, in the game's language. While you type, letters are hidden from other mods' hotkeys.
- Sort by the shop's order, by name or by price, remembered per shop. The Category list only shows what the shop sells, with seeds split into crop seeds, tree saplings and flower seeds.
- Favourite stars that follow the item into every shop, kept per player and per save.
- Shift+click buys 5 and Ctrl+Shift+click buys 25. Right-click opens an amount picker with typing, the mouse wheel, Max, a live total and the limit that caps the amount. Items sold one at a time skip the picker.
- Bought items go straight into the backpack. A full bag refuses the purchase with no charge.
- A big purchase (25% of your gold and at least 500g by default) asks for confirmation first.
- Controller support (untested).
- Generic Mod Config Menu support, optional.
