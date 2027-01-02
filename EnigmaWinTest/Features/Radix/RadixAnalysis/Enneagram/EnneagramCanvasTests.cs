// EnneagramCanvasTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2027.

using System;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Enneagram.UI;
using NUnit.Framework;

namespace EnigmaWinTest.Features.Radix.RadixAnalysis.Enneagram;

[TestFixture]
[Apartment(ApartmentState.STA)]
public class EnneagramCanvasTests
{
    /// <summary>All types are at the same distance from the centre, whatever the shape of the available space.</summary>
    [TestCase(600, 600)]
    [TestCase(1200, 300)]
    [TestCase(300, 900)]
    public void Figure_StaysCircular(double width, double height)
    {
        var circles = Enumerable.Range(0, 9).Select(i =>
        {
            var angle = (i * 40.0 - 90.0) * Math.PI / 180.0;
            return new EnneagramCircleData(i + 1, "", 0.5 + 0.38 * Math.Cos(angle), 0.5 + 0.38 * Math.Sin(angle), Colors.Red, "", 1.0);
        }).ToList();
        var canvas = new EnneagramCanvas { Circles = circles, Lines = [new EnneagramLineData(3, 6)] };
        canvas.Measure(new Size(width, height));
        canvas.Arrange(new Rect(0, 0, width, height));
        canvas.UpdateLayout();

        var distances = canvas.Children.OfType<Ellipse>().Select(e =>
            Math.Sqrt(Math.Pow(Canvas.GetLeft(e) + e.Width / 2 - width / 2, 2) +
                      Math.Pow(Canvas.GetTop(e) + e.Height / 2 - height / 2, 2))).ToList();

        Assert.That(distances, Has.Count.EqualTo(9));
        Assert.That(distances, Has.All.EqualTo(0.38 * Math.Min(width, height)).Within(1e-6));
    }
}
