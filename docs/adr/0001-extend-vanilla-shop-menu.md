# Extend the vanilla shop screen instead of replacing it

Shopwise adds its toolbar, filtering and click handling to the game's own shop screen. It does not open a custom menu in its place the way Better Crafting and Happy Home Designer do. We keep the vanilla layout anyway, so a custom menu would gain us nothing. It would also break every mod that hooks the vanilla shop: DeluxeJournal's purchase tracking, the Qi, Joja, SVE and RSV shop themes, and price mods such as FriendshipsAffectPrices. We would also have to redraw each of those themes ourselves.

## Consequences

- Anything Shopwise draws has to fit around the vanilla layout. Wanting a new layout later would mean revisiting this decision.
- Every purchase must still go through the vanilla purchase path, so other mods see it.
