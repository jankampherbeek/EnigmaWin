// SideBySidePanelTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EnigmaWin.Sources.Features.Shared.Layout;

namespace EnigmaWintest.Features.Shared.Layout;

/// <summary>Tests for the layout of SideBySidePanel: two children, minimum width 232, column spacing 16.</summary>
[TestFixture]
[Apartment(ApartmentState.STA)]
public class SideBySidePanelTests
{
    private static (SideBySidePanel Panel, Rect First, Rect Second) Layout(double width)
    {
        var first  = new Border { Height = 100 };
        var second = new Border { Height = 60, VerticalAlignment = VerticalAlignment.Top };
        var panel  = new SideBySidePanel { MinItemWidth = 232, ColumnSpacing = 16, RowSpacing = 20 };
        panel.Children.Add(first);
        panel.Children.Add(second);
        panel.Measure(new Size(width, double.PositiveInfinity));
        panel.Arrange(new Rect(0, 0, width, panel.DesiredSize.Height));
        return (panel, Bounds(first, panel), Bounds(second, panel));
    }

    private static Rect Bounds(FrameworkElement child, Visual panel) =>
        child.TransformToAncestor(panel).TransformBounds(new Rect(0, 0, child.ActualWidth, child.ActualHeight));

    [Test]
    public void ChildrenAreSideBySide_WhenBothFit()
    {
        var (panel, first, second) = Layout(480);
        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(new Rect(0, 0, 232, 100)));
            Assert.That(second, Is.EqualTo(new Rect(248, 0, 232, 60)));
            Assert.That(panel.DesiredSize.Height, Is.EqualTo(100));
        });
    }

    [Test]
    public void ChildrenAreBelowEachOther_WhenTooNarrow()
    {
        var (panel, first, second) = Layout(479);
        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(new Rect(0, 0, 479, 100)));
            Assert.That(second, Is.EqualTo(new Rect(0, 120, 479, 60)));
            Assert.That(panel.DesiredSize.Height, Is.EqualTo(180));
        });
    }

    [Test]
    public void UnlimitedWidth_IsSupported()
    {
        var panel = new SideBySidePanel { MinItemWidth = 232 };
        panel.Children.Add(new Border { Width = 100, Height = 10 });
        panel.Children.Add(new Border { Width = 50, Height = 10 });
        panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Assert.That(panel.DesiredSize, Is.EqualTo(new Size(216, 10)));
    }
}
