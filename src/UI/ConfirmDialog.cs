using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace Shopwise.UI;

/// <summary>
/// The Big Purchase question for click buys, opened as a child menu of the shop. It is drawn like
/// the amount picker: a vanilla tooltip box with the item as its bold title, the question in
/// smallFont, and Buy and Cancel text buttons. Enter or Buy runs the purchase; Esc (or the menu
/// key, which the controller's B button sends) or Cancel closes it.
/// </summary>
internal sealed class ConfirmDialog : IClickableMenu
{
    private const int YesId = 101;
    private const int NoId = 102;

    private const int Pad = 20;
    private const int IconSize = 64;
    private const int TitleGap = 12;
    private const int ButtonHeight = 52;
    private const int MinButtonWidth = 144;
    private const int ButtonGap = 12;
    private const int MinWidth = 480;
    private const int MaxWidth = 720;

    /// <summary>Draw offset that centres dialogueFont's capitals (6 to 36 px below the draw position) beside the 64 px icon.</summary>
    private const int TitleTextTop = (IconSize - 30) / 2 - 6;

    private readonly ISalable item;
    private readonly string rawMessage;
    private readonly Action onYes;
    private readonly ClickableComponent yesButton;
    private readonly ClickableComponent noButton;
    private string message = "";
    private bool done;
    private bool yesHovered;
    private bool noHovered;

    /// <summary>
    /// True while the controller's A button is still held from the press that opened the dialog.
    /// Game1 repeats a held A as clicks after 650 ms, which would land on the snapped button.
    /// </summary>
    private bool waitForAButtonRelease;

    /// <param name="item">The item being bought, shown as the title.</param>
    /// <param name="message">The question, already translated.</param>
    /// <param name="onYes">Runs the purchase. Called after the dialog has closed.</param>
    public ConfirmDialog(ISalable item, string message, Action onYes)
    {
        this.item = item;
        rawMessage = message;
        this.onYes = onYes;

        yesButton = new ClickableComponent(Rectangle.Empty, "Yes")
        {
            myID = YesId,
            rightNeighborID = NoId,
        };
        noButton = new ClickableComponent(Rectangle.Empty, "No")
        {
            myID = NoId,
            leftNeighborID = YesId,
        };
        Layout();

        // populateClickableComponentList only finds public fields, so list the buttons directly.
        allClickableComponents = new List<ClickableComponent> { yesButton, noButton };
        waitForAButtonRelease = Game1.input.GetGamePadState().IsButtonDown(Buttons.A);
        if (Game1.options.SnappyMenus)
            snapToDefaultClickableComponent();
    }

    /// <summary>The controller starts on Cancel, as the vanilla dialog starts on No, so a stray A press doesn't spend.</summary>
    public override void snapToDefaultClickableComponent()
    {
        currentlySnappedComponent = getComponentWithID(NoId);
        snapCursorToCurrentSnappedComponent();
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (waitForAButtonRelease)
            return;

        if (yesButton.containsPoint(x, y))
            Confirm();
        else if (noButton.containsPoint(x, y))
            Cancel();
    }

    public override void receiveKeyPress(Keys key)
    {
        if (key == Keys.Enter)
            Confirm();
        else if (key == Keys.Escape || Game1.options.doesInputListContain(Game1.options.menuButton, key))
            Cancel();
        else if (Game1.options.SnappyMenus)
            base.receiveKeyPress(key); // controller and arrow-key navigation between the buttons
    }

    public override void update(GameTime time)
    {
        base.update(time);
        if (waitForAButtonRelease && !Game1.input.GetGamePadState().IsButtonDown(Buttons.A))
            waitForAButtonRelease = false;
    }

    public override void performHoverAction(int x, int y)
    {
        yesHovered = yesButton.containsPoint(x, y);
        noHovered = noButton.containsPoint(x, y);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        Layout();
        if (Game1.options.SnappyMenus)
            snapToDefaultClickableComponent();
    }

    public override void draw(SpriteBatch b)
    {
        b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.5f);
        VanillaUi.DrawTooltipBox(b, xPositionOnScreen, yPositionOnScreen, width, height);

        int left = xPositionOnScreen + Pad;
        int innerWidth = width - 2 * Pad;
        int y = yPositionOnScreen + Pad;

        item.drawInMenu(b, new Vector2(left, y), 1f, 1f, 0.9f, StackDrawType.Hide, Color.White, true);
        int titleX = left + IconSize + TitleGap;
        string title = VanillaUi.Ellipsize(Game1.dialogueFont, item.DisplayName, left + innerWidth - titleX);
        VanillaUi.DrawBoldTitle(b, title, new Vector2(titleX, y + TitleTextTop));
        y += IconSize + 12;
        VanillaUi.DrawDivider(b, xPositionOnScreen + 12, y, width - 24);
        y += 4 + 16;

        Utility.drawTextWithShadow(b, message, Game1.smallFont, new Vector2(left, y), Game1.textColor);

        VanillaUi.DrawTextButton(b, yesButton.bounds, I18n("confirm.yes"), enabled: true, yesHovered);
        VanillaUi.DrawTextButton(b, noButton.bounds, I18n("confirm.no"), enabled: true, noHovered);
        drawMouse(b);
    }

    /// <summary>Sizes the box to the title and question, centres it on screen and puts the buttons bottom right, Buy left of Cancel.</summary>
    private void Layout()
    {
        int titleWidth = (int)Game1.dialogueFont.MeasureString(item.DisplayName).X + IconSize + TitleGap + 2 * Pad;
        int messageWidth = (int)Game1.smallFont.MeasureString(rawMessage).X + 2 * Pad;
        width = Math.Min(Math.Clamp(Math.Max(titleWidth, messageWidth), MinWidth, MaxWidth), Game1.uiViewport.Width - 32);

        int innerWidth = width - 2 * Pad;
        message = Game1.parseText(rawMessage, Game1.smallFont, innerWidth);
        int messageHeight = (int)Game1.smallFont.MeasureString(message).Y;
        height = Pad + IconSize + 12 + 4 + 16 + messageHeight + 20 + ButtonHeight + Pad;
        xPositionOnScreen = Game1.uiViewport.Width / 2 - width / 2;
        yPositionOnScreen = Game1.uiViewport.Height / 2 - height / 2;

        int noWidth = ButtonWidth(I18n("confirm.no"));
        int yesWidth = ButtonWidth(I18n("confirm.yes"));
        int buttonY = yPositionOnScreen + height - Pad - ButtonHeight;
        int noX = xPositionOnScreen + width - Pad - noWidth;
        noButton.bounds = new Rectangle(noX, buttonY, noWidth, ButtonHeight);
        yesButton.bounds = new Rectangle(noX - ButtonGap - yesWidth, buttonY, yesWidth, ButtonHeight);
    }

    private static int ButtonWidth(string label) => Math.Max(MinButtonWidth, (int)Game1.smallFont.MeasureString(label).X + 48);

    private void Confirm()
    {
        if (done)
            return;
        done = true;
        Game1.playSound("smallSelect");
        ChildMenu.Exit(this);
        try
        {
            onYes();
        }
        catch (Exception ex)
        {
            // The dialog is already closed; the shop stays open and usable.
            ModEntry.LogErrorOnce("Buying after the Big Purchase question", ex);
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

    private static string I18n(string key) => ModEntry.ModHelper.Translation.Get(key);
}
