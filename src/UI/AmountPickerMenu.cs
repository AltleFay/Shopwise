using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Shopwise.Game;
using Shopwise.Logic;
using StardewValley;
using StardewValley.Menus;

namespace Shopwise.UI;

/// <summary>
/// The Bulk Purchase amount picker, opened as a child menu of the shop and centred on the clicked
/// row. It is drawn like a vanilla tooltip: the item's icon and name as the bold title, a number
/// field in vanilla text box art with a blinking caret, a hint line, the live total, the limit
/// line, and Max and Buy buttons. Digits and Backspace edit the amount, the wheel steps it (Shift
/// for 10), Max jumps to the most that can be bought, and Enter or Buy buys. A Big Purchase asks
/// for a second press first. Esc, the menu key (the controller's B button) or a click outside
/// closes it. On a controller, d-pad left and right step the amount by 1, the shoulder buttons by
/// 10, and A presses the button the cursor is on (it starts on Buy). Limits are read again when
/// it opens and just before buying.
/// </summary>
internal sealed class AmountPickerMenu : IClickableMenu
{
    private const int FieldId = 201;
    private const int MaxId = 202;
    private const int BuyId = 203;

    /// <summary>Inner padding of the tooltip box.</summary>
    private const int Pad = 20;
    private const int IconSize = 64;
    private const int TitleGap = 12;
    private const int FieldHeight = 48;
    private const int MaxButtonWidth = 112;
    private const int LineHeight = 28;
    private const int TotalLineHeight = 36;
    private const int BuyHeight = 52;
    private const int MinWidth = 480;
    private const int MaxWidth = 720;
    private const int StartAmount = 5;

    /// <summary>TextBox.Draw's caret: 4 px wide, 32 px tall, 8 px below the box top, 2 px after the text, blinking every 500 ms.</summary>
    private const int CaretWidth = 4;
    private const int CaretHeight = 32;
    private const int CaretTop = 8;

    /// <summary>Draw offset that centres dialogueFont's digits (9 to 36 px below the draw position) in the 48 px field.</summary>
    private const int FieldTextTop = 2;

    private readonly ShopMenu shop;
    private readonly ISalable item;
    private readonly int clickX;
    private readonly int clickY;
    private readonly Rectangle anchor;
    private readonly ClickableComponent fieldComponent;
    private readonly ClickableComponent maxButton;
    private readonly ClickableComponent buyButton;

    /// <summary>A vanilla text box used only to draw the field's art. It is never selected, so it never takes the keyboard.</summary>
    private readonly TextBox fieldArt;

    private LimitInput limits;
    private LimitReason reason;
    private AmountPicker picker;
    private bool done;
    private bool maxHovered;
    private bool buyHovered;

    /// <summary>True while the controller's A button is still held from the press that opened the picker.</summary>
    private bool waitForAButtonRelease;

    /// <param name="shop">The shop this opens over.</param>
    /// <param name="item">The stock row's item. It must be in the shop's stock.</param>
    /// <param name="anchor">The clicked row's bounds, which the picker is centred on.</param>
    /// <param name="clickX">The click position, passed on to the vanilla purchase.</param>
    /// <param name="clickY">The click position, passed on to the vanilla purchase.</param>
    public AmountPickerMenu(ShopMenu shop, ISalable item, Rectangle anchor, int clickX, int clickY)
    {
        this.shop = shop;
        this.item = item;
        this.anchor = anchor;
        this.clickX = clickX;
        this.clickY = clickY;

        limits = LimitsReader.Read(shop, item);
        (int max, LimitReason limitReason) = PurchaseLimits.Compute(limits);
        reason = limitReason;
        picker = new AmountPicker(max, Math.Min(StartAmount, max));

        fieldArt = new TextBox(Game1.content.Load<Texture2D>(VanillaUi.TextBoxTextureAsset), null, Game1.dialogueFont, Game1.textColor);

        fieldComponent = new ClickableComponent(Rectangle.Empty, "Amount")
        {
            myID = FieldId,
            rightNeighborID = MaxId,
            downNeighborID = BuyId,
        };
        maxButton = new ClickableComponent(Rectangle.Empty, "Max")
        {
            myID = MaxId,
            leftNeighborID = FieldId,
            downNeighborID = BuyId,
        };
        buyButton = new ClickableComponent(Rectangle.Empty, "Buy")
        {
            myID = BuyId,
            upNeighborID = MaxId,
        };
        Layout();

        // populateClickableComponentList only finds public fields, so list the components directly.
        allClickableComponents = new List<ClickableComponent> { fieldComponent, maxButton, buyButton };
        waitForAButtonRelease = Game1.input.GetGamePadState().IsButtonDown(Buttons.A);
        if (Game1.options.SnappyMenus)
            snapToDefaultClickableComponent();
    }

    /// <summary>The controller starts on the Buy button, so A buys the amount shown.</summary>
    public override void snapToDefaultClickableComponent()
    {
        currentlySnappedComponent = getComponentWithID(BuyId);
        snapCursorToCurrentSnappedComponent();
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (done || waitForAButtonRelease)
            return;

        if (maxButton.containsPoint(x, y))
            PressMax();
        else if (buyButton.containsPoint(x, y))
            PressBuy();
        else if (!isWithinBounds(x, y))
            Cancel();
        // A click on the field or elsewhere inside the box does nothing: typing works anywhere.
    }

    public override void receiveRightClick(int x, int y, bool playSound = true)
    {
        if (!done && !isWithinBounds(x, y))
            Cancel();
    }

    public override void receiveKeyPress(Keys key)
    {
        if (done)
            return;

        if (TryGetDigit(key, out char digit))
        {
            picker.TypeDigit(digit);
        }
        else if (key == Keys.Back)
        {
            picker.Backspace();
        }
        else if (key == Keys.Enter)
        {
            PressBuy();
        }
        else if (key == Keys.Escape || Game1.options.doesInputListContain(Game1.options.menuButton, key))
        {
            Cancel();
        }
        // The game sends the d-pad and left stick as the move keys, repeating while held.
        else if (Game1.options.gamepadControls && Game1.options.doesInputListContain(Game1.options.moveLeftButton, key))
        {
            Step(-1);
        }
        else if (Game1.options.gamepadControls && Game1.options.doesInputListContain(Game1.options.moveRightButton, key))
        {
            Step(1);
        }
        else if (Game1.options.SnappyMenus)
        {
            base.receiveKeyPress(key); // controller and arrow-key navigation between the controls
        }
    }

    public override void receiveGamePadButton(Buttons button)
    {
        if (done)
            return;

        if (button == Buttons.LeftShoulder)
            Step(-10);
        else if (button == Buttons.RightShoulder)
            Step(10);
    }

    public override void receiveScrollWheelAction(int direction)
    {
        if (done)
            return;

        KeyboardState keys = Game1.input.GetKeyboardState();
        int size = keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift) ? 10 : 1;
        Step(direction > 0 ? size : -size);
    }

    public override void update(GameTime time)
    {
        base.update(time);
        if (waitForAButtonRelease && !Game1.input.GetGamePadState().IsButtonDown(Buttons.A))
            waitForAButtonRelease = false;
    }

    public override void performHoverAction(int x, int y)
    {
        maxHovered = picker.Max > 0 && maxButton.containsPoint(x, y);
        buyHovered = picker.Max > 0 && buyButton.containsPoint(x, y);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        Layout();
        if (Game1.options.SnappyMenus)
            snapToDefaultClickableComponent();
    }

    public override void draw(SpriteBatch b)
    {
        VanillaUi.DrawTooltipBox(b, xPositionOnScreen, yPositionOnScreen, width, height);

        int left = xPositionOnScreen + Pad;
        int innerWidth = width - 2 * Pad;
        int y = yPositionOnScreen + Pad;

        // Title: the item's icon and name, like a tooltip's bold title, over the tooltip divider.
        item.drawInMenu(b, new Vector2(left, y), 1f, 1f, 0.9f, StackDrawType.Hide, Color.White, true);
        int titleX = left + IconSize + TitleGap;
        string title = VanillaUi.Ellipsize(Game1.dialogueFont, item.DisplayName, left + innerWidth - titleX);
        VanillaUi.DrawBoldTitle(b, title, new Vector2(titleX, y + TitleTextTop));
        y += IconSize + 12;
        VanillaUi.DrawDivider(b, xPositionOnScreen + 12, y, width - 24);
        y += 4 + 16;

        // The number field: vanilla text box art, the amount in dialogueFont, and TextBox's blinking caret.
        Rectangle field = fieldComponent.bounds;
        fieldArt.X = field.X;
        fieldArt.Y = field.Y;
        fieldArt.Width = field.Width;
        fieldArt.Draw(b);
        string amount = picker.Amount.ToString();
        Utility.drawTextWithShadow(b, amount, Game1.dialogueFont, new Vector2(field.X + 16, field.Y + FieldTextTop), Game1.textColor);
        if (Game1.currentGameTime.TotalGameTime.TotalMilliseconds % 1000.0 >= 500.0)
        {
            int textWidth = (int)Game1.dialogueFont.MeasureString(amount).X;
            b.Draw(Game1.staminaRect, new Rectangle(field.X + 16 + textWidth + 2, field.Y + CaretTop, CaretWidth, CaretHeight), Game1.textColor);
        }
        VanillaUi.DrawTextButton(b, maxButton.bounds, I18n("picker.max"), picker.Max > 0, maxHovered);
        y += FieldHeight + 8;

        // How to use it.
        string hint = I18n(ShopSession.UsingGamepad ? "picker.hint.gamepad" : "picker.hint");
        b.DrawString(Game1.smallFont, VanillaUi.Ellipsize(Game1.smallFont, hint, innerWidth), new Vector2(left, VanillaUi.SmallFontY(y, LineHeight)), VanillaUi.HintColor);
        y += LineHeight + 12;

        // Live total, with the currency coin or trade item icon as the shop rows show them.
        DrawTotal(b, left, VanillaUi.SmallFontY(y, TotalLineHeight));
        y += TotalLineHeight + 4;

        // The limit and its reason.
        string limit = VanillaUi.Ellipsize(Game1.smallFont, LimitText(), innerWidth);
        Utility.drawTextWithShadow(b, limit, Game1.smallFont, new Vector2(left, VanillaUi.SmallFontY(y, LineHeight)), Game1.textColor * 0.8f);

        // Buy: greyed out with "Can't buy" when nothing can be bought.
        VanillaUi.DrawTextButton(b, buyButton.bounds, BuyText(), picker.Max > 0, buyHovered || picker.AwaitingConfirm);

        drawMouse(b);
    }

    /// <summary>Draw offset that centres dialogueFont's capitals (6 to 36 px below the draw position) beside the 64 px icon.</summary>
    private const int TitleTextTop = (IconSize - 30) / 2 - 6;

    /// <summary>The panel, centred on the clicked row and kept on screen, and the controls inside it.</summary>
    private void Layout()
    {
        int titleWidth = (int)Game1.dialogueFont.MeasureString(item.DisplayName).X + IconSize + TitleGap + 2 * Pad;
        width = Math.Min(Math.Clamp(titleWidth, MinWidth, MaxWidth), Game1.uiViewport.Width - 32);
        height = Pad + IconSize + 12 + 4 + 16 + FieldHeight + 8 + LineHeight + 12 + TotalLineHeight + 4 + LineHeight + 16 + BuyHeight + Pad;
        xPositionOnScreen = Math.Clamp(anchor.Center.X - width / 2, 0, Math.Max(0, Game1.uiViewport.Width - width));
        yPositionOnScreen = Math.Clamp(anchor.Center.Y - height / 2, 0, Math.Max(0, Game1.uiViewport.Height - height));

        int left = xPositionOnScreen + Pad;
        int innerWidth = width - 2 * Pad;
        int fieldY = yPositionOnScreen + Pad + IconSize + 12 + 4 + 16;
        fieldComponent.bounds = new Rectangle(left, fieldY, innerWidth - MaxButtonWidth - 12, FieldHeight);
        maxButton.bounds = new Rectangle(left + innerWidth - MaxButtonWidth, fieldY, MaxButtonWidth, FieldHeight);
        buyButton.bounds = new Rectangle(left, yPositionOnScreen + height - Pad - BuyHeight, innerWidth, BuyHeight);
    }

    private void DrawTotal(SpriteBatch b, int x, int y)
    {
        string label = I18n("picker.total");
        Utility.drawTextWithShadow(b, label, Game1.smallFont, new Vector2(x, y), Game1.textColor);
        x += (int)Game1.smallFont.MeasureString(label).X + 10;

        (int goldTotal, int tradeTotal) = Totals();
        string tradeItemId = TradeItemId;
        bool showTrade = limits.TradePerUnit > 0 && tradeItemId.Length > 0;
        bool showMoney = limits.UnitPrice > 0 || !showTrade;
        if (showMoney)
            x += VanillaUi.DrawAmountWithCurrency(b, Utility.getNumberWithCommas(goldTotal), shop.currency, x, y) + 16;
        if (showTrade)
            VanillaUi.DrawAmountWithItem(b, Utility.getNumberWithCommas(tradeTotal), tradeItemId, x, y);
    }

    private void Step(int delta)
    {
        picker.Step(delta);
        Game1.playSound("smallSelect");
    }

    /// <summary>The Max button: the amount jumps to the most that can be bought.</summary>
    private void PressMax()
    {
        if (picker.Max == 0)
        {
            Game1.playSound("cancel");
            return;
        }
        picker.SetToMax();
        Game1.playSound("smallSelect");
    }

    /// <summary>Enter or the Buy button: buys, or for a Big Purchase asks once first.</summary>
    private void PressBuy()
    {
        if (picker.Max == 0)
        {
            Game1.playSound("cancel");
            return;
        }

        if (picker.Press(IsBigPurchase()) == PickerPress.AskConfirm)
        {
            Game1.playSound("smallSelect");
            return;
        }

        // Stock or gold may have changed while the picker was open.
        if (!shop.itemPriceAndStock.ContainsKey(item))
        {
            Cancel();
            return;
        }

        LimitInput fresh = LimitsReader.Read(shop, item);
        (int max, LimitReason freshReason) = PurchaseLimits.Compute(fresh);
        if (max < picker.Amount)
        {
            // Show the new numbers and let the player decide again, rather than buying a different amount.
            limits = fresh;
            reason = freshReason;
            picker = new AmountPicker(max, max);
            Game1.playSound("cancel");
            return;
        }

        done = true;
        Game1.playSound("purchaseClick");
        int count = picker.Amount;
        ChildMenu.Exit(this);
        try
        {
            PurchaseService.Buy(shop, item, count, clickX, clickY);
        }
        catch (Exception ex)
        {
            // The picker is already closed; the shop stays open and usable.
            ModEntry.LogErrorOnce("Buying from the amount picker", ex);
        }
    }

    private void Cancel()
    {
        if (done)
            return;
        done = true;
        Game1.playSound("bigDeSelect");
        ChildMenu.Exit(this);
    }

    private bool IsBigPurchase()
    {
        (int goldTotal, int tradeTotal) = Totals();
        return BigPurchaseRule.NeedsConfirm(goldTotal, limits.Gold, tradeTotal, limits.TradeHeld, PurchaseService.ConfirmSettingsFor(shop));
    }

    private (int Gold, int Trade) Totals() =>
        (PurchaseService.Total(limits.UnitPrice, picker.Amount), PurchaseService.Total(limits.TradePerUnit, picker.Amount));

    private string TradeItemId => shop.itemPriceAndStock.TryGetValue(item, out ItemStockInformation? stock) ? stock.TradeItem ?? "" : "";

    private string BuyText()
    {
        if (picker.Max == 0)
            return I18n("picker.cantBuy");
        if (picker.AwaitingConfirm)
        {
            (int goldTotal, int tradeTotal) = Totals();
            string total = PurchaseService.FormatTotal(shop.currency, goldTotal, tradeTotal, TradeItemId.Length > 0 ? TradeItemId : null);
            return I18n("picker.confirm", new { total });
        }
        return I18n("picker.buy", new { n = Utility.getNumberWithCommas(picker.Amount) });
    }

    /// <summary>
    /// The line under the total. With something to buy it names what caps the amount
    /// ("Max 1 · limited by your Qi Gems"); with nothing it says why ("Not enough gold").
    /// </summary>
    private string LimitText()
    {
        string n = Utility.getNumberWithCommas(picker.Max);
        bool none = picker.Max <= 0;
        string currency = I18n("currency." + (PurchaseService.HasCurrencyName(shop.currency) ? shop.currency : 0));
        string item = TradeItemId.Length > 0 ? ItemRegistry.GetDataOrErrorItem(TradeItemId).DisplayName : "";
        return reason switch
        {
            LimitReason.BagFull => I18n(none ? "limit.bagFull.none" : "limit.bagFull", new { n }),
            LimitReason.NotEnoughGold => I18n(none ? "limit.money.none" : "limit.money", new { n, currency }),
            LimitReason.NotEnoughTradeItems => I18n(none ? "limit.trade.none" : "limit.trade", new { n, item }),
            LimitReason.StockLimit => I18n(none ? "limit.stock.none" : "limit.stock", new { n }),
            LimitReason.StackLimit => I18n("limit.stack", new { n }),
            _ => "",
        };
    }

    private static bool TryGetDigit(Keys key, out char digit)
    {
        digit = '\0';
        if (key >= Keys.D0 && key <= Keys.D9)
            digit = (char)('0' + (key - Keys.D0));
        else if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
            digit = (char)('0' + (key - Keys.NumPad0));
        return digit != '\0';
    }

    private static string I18n(string key) => ModEntry.ModHelper.Translation.Get(key);

    private static string I18n(string key, object tokens) => ModEntry.ModHelper.Translation.Get(key, tokens);
}
