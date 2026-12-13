using Shopwise.Logic;
using Xunit;

namespace Shopwise.Tests;

public class ToolbarLayoutTests
{
    static void AssertChildrenValid(ToolbarBoxes boxes)
    {
        var bar = boxes.Bar;
        var category = boxes.Category!;

        // Shop Search fills the strip's height; the 44 px controls are centred in it.
        Assert.Equal(bar.Y, boxes.Search.Y);
        Assert.Equal(48, boxes.Search.H);
        Assert.Equal(48, bar.H);
        foreach (var control in new[] { boxes.Sort, category, boxes.Star })
        {
            Assert.Equal(44, control.H);
            Assert.Equal(bar.Y + 2, control.Y);
        }

        // Left to right, with a 12 px gap between neighbours, filling the strip.
        Assert.Equal(bar.X, boxes.Search.X);
        Assert.Equal(boxes.Search.Right + 12, boxes.Sort.X);
        Assert.Equal(boxes.Sort.Right + 12, category.X);
        Assert.Equal(category.Right + 12, boxes.Star.X);
        Assert.Equal(bar.Right, boxes.Star.Right);
        Assert.Equal(216, boxes.Sort.W);
        Assert.Equal(280, category.W);
        Assert.Equal(44, boxes.Star.W);
    }

    [Fact]
    public void AbovePanelJoinsTheListFrame()
    {
        var boxes = ToolbarLayout.Compute(100, 200, 1080);
        Assert.Equal(ToolbarMode.Above, boxes.Mode);
        // Same X and width as the list frame, ending at its top edge.
        Assert.Equal(new Box(100, 112, 1080, 88), boxes.Panel);
        Assert.Equal(200, boxes.Panel!.Bottom);
        Assert.Equal(24, ToolbarLayout.PanelOverlap);
    }

    [Fact]
    public void AboveControlsHaveEvenPadding()
    {
        var boxes = ToolbarLayout.Compute(100, 200, 1080);
        var panel = boxes.Panel!;
        // 16 px frame plus 12 px padding above, 12 px padding to the list frame below.
        Assert.Equal(panel.Y + 28, boxes.Bar.Y);
        Assert.Equal(panel.Bottom - 12, boxes.Bar.Bottom);
        // 16 px frame plus 12 px padding on the left.
        Assert.Equal(new Box(128, 140, 1008, 48), boxes.Bar);
    }

    [Fact]
    public void AboveModeNumbers()
    {
        var boxes = ToolbarLayout.Compute(100, 200, 1080);
        Assert.Equal(new Box(128, 140, 432, 48), boxes.Search);
        Assert.Equal(new Box(572, 142, 216, 44), boxes.Sort);
        Assert.Equal(new Box(800, 142, 280, 44), boxes.Category);
        Assert.Equal(new Box(1092, 142, 44, 44), boxes.Star);
        AssertChildrenValid(boxes);
    }

    [Fact]
    public void WithoutCategorySearchTakesTheSpace()
    {
        var boxes = ToolbarLayout.Compute(100, 200, 1080, withCategory: false);
        Assert.Null(boxes.Category);
        Assert.Equal(new Box(128, 140, 724, 48), boxes.Search);
        Assert.Equal(new Box(864, 142, 216, 44), boxes.Sort);
        Assert.Equal(new Box(1092, 142, 44, 44), boxes.Star);
    }

    [Fact]
    public void AboveModeAtBoundary()
    {
        var boxes = ToolbarLayout.Compute(100, 92, 1080);
        Assert.Equal(ToolbarMode.Above, boxes.Mode);
        Assert.Equal(4, boxes.Panel!.Y);
    }

    [Fact]
    public void EdgeModeJustBelowBoundary()
    {
        var boxes = ToolbarLayout.Compute(100, 91, 1080);
        Assert.Equal(ToolbarMode.Edge, boxes.Mode);
        Assert.Null(boxes.Panel);
        // Centred on the frame's top edge.
        Assert.Equal(67, boxes.Bar.Y);
    }

    [Fact]
    public void EdgeModeAt150PercentUi()
    {
        // 1080p at 150% UI: the shop sits at y = 720 / 2 - 340 = 20.
        var boxes = ToolbarLayout.Compute(100, 20, 1080);
        Assert.Equal(ToolbarMode.Edge, boxes.Mode);
        Assert.Null(boxes.Panel);
        Assert.Equal(new Box(128, 0, 1008, 48), boxes.Bar);
        AssertChildrenValid(boxes);
    }

    [Fact]
    public void EdgeModeBarYIsClampedToZero()
    {
        var boxes = ToolbarLayout.Compute(100, 8, 1080);
        Assert.Equal(ToolbarMode.Edge, boxes.Mode);
        Assert.Equal(0, boxes.Bar.Y);
        AssertChildrenValid(boxes);
    }

    [Theory]
    [InlineData(100, 200, 1080)] // Above
    [InlineData(100, 92, 1080)]  // Above, boundary
    [InlineData(100, 20, 1080)]  // Edge
    [InlineData(100, 8, 1080)]   // Edge, clamped
    public void ControlsEndBeforeVanillaCloseButton(int menuX, int menuY, int menuWidth)
    {
        // Vanilla's close button starts at menuX + menuWidth - 36; the controls stop 8 px before it.
        var boxes = ToolbarLayout.Compute(menuX, menuY, menuWidth);
        Assert.True(boxes.Bar.Right <= menuX + menuWidth - 44);
        Assert.True(boxes.Star.Right <= menuX + menuWidth - 44);
    }

    [Theory]
    [InlineData(100, 200, 1080)]
    [InlineData(100, 20, 1080)]
    public void SearchStaysUsableOnANarrowMenu(int menuX, int menuY, int menuWidth)
    {
        var boxes = ToolbarLayout.Compute(menuX, menuY, menuWidth);
        Assert.True(boxes.Search.W >= 200);
    }

    [Fact]
    public void BoxContainsIsHalfOpen()
    {
        var box = new Box(10, 20, 30, 40);
        Assert.True(box.Contains(10, 20));
        Assert.True(box.Contains(39, 59));
        Assert.False(box.Contains(40, 20));
        Assert.False(box.Contains(10, 60));
        Assert.False(box.Contains(9, 20));
        Assert.Equal(40, box.Right);
        Assert.Equal(60, box.Bottom);
    }
}
