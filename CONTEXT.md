# Shopwise

A Stardew Valley mod that makes Item Shops faster to use (search, categories, favourites, bulk buying) while keeping the vanilla look.

## Language

**Item Shop**:
Any screen where the player buys items from a shop's stock: counter shops (Pierre, Clint, Willy, Krobus, expansion shops and so on), themed shops (Qi's gem shop, Desert Trader, Casino, JojaMart, Dwarf, Lost Items) and pop-up shops (Traveling Cart, Bookseller, festival stalls). Each keeps its own visual theme.
_Avoid_: shop UI, store, shop menu (too broad: also covers the animal, building and catalogue screens)

**Dresser**:
The player's clothing storage. It borrows the Item Shop screen but is not an Item Shop: nothing costs money and every item is one of a kind. It stays vanilla for now; Shop Search, sorting and a reworked category filter for it are planned for a later version, with no buying features.

**Animal Shop**:
Marnie's screen for buying farm animals. Out of scope for Shopwise; any rework would be a separate mod.

**Building Shop**:
Robin's or the Wizard's construction screen. Out of scope for Shopwise; any rework would be a separate mod.

**Catalogue**:
The furniture and wallpaper catalogue screens. Out of scope; Happy Home Designer owns them.

**Known Info**:
A fact about an item that the farmer already knows, or could check in a vanilla menu without leaving the shop. Shopwise may only show Known Info; anything else feels like cheating.
_Avoid_: hints, spoilers, lookup data

**Category**:
The group a shop item belongs to: the game's own item category, given a readable name, except that seeds are split into Crop Seeds, Tree Saplings and Flower Seeds. An item with no category falls under Other. The player filters an Item Shop by one Category at a time.
_Avoid_: tab, type, group

**Shop Search**:
The text the player types to narrow an Item Shop to items whose displayed name contains it. Typing anywhere in the shop goes into Shop Search. Shop Search, the Category filter and the favourites filter all narrow the list together.
_Avoid_: find, filter box

**Bulk Purchase**:
Buying a chosen amount of one item in a single step. The most the player can choose is whichever is lower: how many fit in their backpack, or how many they can pay for (in gold or in trade items). Bought items go straight into the backpack, never onto the cursor.
_Avoid_: bulk buy, multi-buy

**Big Purchase**:
A single purchase whose total is at least a set share of what the player holds (25% by default), and at least a floor amount (500g by default). The shop asks the player to confirm a Big Purchase. Separate purchases are never added together to make one.
_Avoid_: expensive buy

**Bag-free Purchase**:
A shop entry that never enters the backpack: a recipe (learned on the spot), a tool upgrade, or the backpack upgrade. It behaves as in vanilla and ignores backpack space.

**Favourite**:
An item the player has starred. A Favourite belongs to the item, not to one shop: it shows as starred in every Item Shop that sells it. Each player has their own Favourites, kept per save file.
_Avoid_: pin, bookmark, starred list

## Relationships

- Shopwise never shows anything that is not **Known Info**
- Every shop item has exactly one **Category**; a filter shows one **Category** or all of them
- A player has zero or more **Favourites** per save; the favourites filter shows only those, alone or together with a **Category**
- Gift tastes would count as **Known Info** only for tastes the farmer has already discovered

## Flagged ambiguities

- Selling stays vanilla: the new controls act only on the shop's stock, never on the player's inventory.
- "Look better" was resolved to mean usability (find and buy faster) with the vanilla look kept. It does not mean new art or themes.
- Owned Count (how many the player already has) was dropped from Shopwise for good.
- Sell price in the shop was dropped: vanilla already shows it in sell mode and through the Price Catalogue.
