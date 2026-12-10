using Shopwise.Logic;
using Xunit;

namespace Shopwise.Tests;

public class AmountPickerTests
{
    [Fact] public void StartsClampedAndSteps()
    {
        var p = new AmountPicker(19, 5);
        p.Step(+10); Assert.Equal(15, p.Amount);
        p.Step(+10); Assert.Equal(19, p.Amount);
        p.Step(-100); Assert.Equal(1, p.Amount);
    }

    [Fact] public void FirstDigitReplacesThenAppends()
    {
        var p = new AmountPicker(999, 5);
        p.TypeDigit('3'); p.TypeDigit('7'); Assert.Equal(37, p.Amount);
        p.TypeDigit('9'); p.TypeDigit('9'); Assert.Equal(999, p.Amount);
    }

    [Fact] public void BackspaceToEmptyMeansOne()
    {
        var p = new AmountPicker(99, 5);
        p.TypeDigit('4'); p.Backspace(); Assert.Equal(1, p.Amount);
    }

    [Fact] public void BigPurchaseNeedsSecondPress()
    {
        var p = new AmountPicker(99, 5);
        Assert.Equal(PickerPress.AskConfirm, p.Press(true));
        Assert.True(p.AwaitingConfirm);
        Assert.Equal(PickerPress.Buy, p.Press(true));
    }

    [Fact] public void ChangingAmountCancelsConfirm()
    {
        var p = new AmountPicker(99, 5);
        p.Press(true); p.Step(1);
        Assert.False(p.AwaitingConfirm);
    }

    [Fact] public void SetToMaxJumpsToMax()
    {
        var p = new AmountPicker(843, 5);
        p.SetToMax();
        Assert.Equal(843, p.Amount);
    }

    [Fact] public void SetToMaxWithNothingToBuyStaysZero()
    {
        var p = new AmountPicker(0, 5);
        p.SetToMax();
        Assert.Equal(0, p.Amount);
    }

    [Fact] public void SetToMaxCancelsConfirm()
    {
        var p = new AmountPicker(99, 5);
        p.Press(true);
        p.SetToMax();
        Assert.False(p.AwaitingConfirm);
        Assert.Equal(99, p.Amount);
    }

    [Fact] public void DigitAfterSetToMaxReplaces()
    {
        var p = new AmountPicker(99, 5);
        p.SetToMax(); p.TypeDigit('7');
        Assert.Equal(7, p.Amount);
    }
}
