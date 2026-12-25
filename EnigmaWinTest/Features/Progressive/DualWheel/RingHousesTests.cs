// RingHousesTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EnigmaWin.Sources.Features.ChartDrawing.WheelDrawing;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Progressive.DualWheel;

namespace EnigmaWintest.Features.Progressive.DualWheel;

/// <summary>Tests for the houses of the ring chart in a dual wheel.</summary>
[TestFixture]
public class RingHousesTests
{
    private const double Delta    = 1e-9;
    private const double RadixAsc = 100.0;

    private static readonly double[] RadixCusps = [100, 130, 160, 190, 220, 250, 280, 310, 340, 10, 40, 70];
    private static readonly double[] RingCusps  = [20, 45, 72, 105, 140, 172, 200, 225, 252, 285, 320, 352];

    private static readonly RingHouses Houses = new(RingCusps, 20.0, 285.0);

    [Test]
    public void ToAngles_SignBased_IsRelativeToRadixAscendant()
    {
        var angles = Houses.ToAngles(DrawingTypes.SignBased, RadixAsc, RadixCusps)!;

        Assert.That(angles.Cusps, Has.Length.EqualTo(12));
        Assert.That(angles.Ascendant, Is.EqualTo(10.0).Within(Delta));
        Assert.That(angles.Mc, Is.EqualTo(275.0).Within(Delta));
        Assert.That(angles.Cusps[1], Is.EqualTo(35.0).Within(Delta));
    }

    [Test]
    public void ToAngles_HouseBased_FollowsRadixHouses()
    {
        var angles = Houses.ToAngles(DrawingTypes.HouseBased, RadixAsc, RadixCusps)!;

        Assert.That(angles.Cusps[3],
            Is.EqualTo(HouseWheelPlotDataBuilder.EclipticToHouseAngle(105.0, RadixCusps)).Within(Delta));
    }

    [TestCase(DrawingTypes.Dial360)]
    [TestCase(DrawingTypes.Dial90)]
    [TestCase(DrawingTypes.Dial45)]
    public void ToAngles_Dial_HasNoHouses(DrawingTypes type) =>
        Assert.That(Houses.ToAngles(type, RadixAsc, RadixCusps), Is.Null);

    [Test]
    public void ToAngles_NoHouses_KeepsAscendantAndMc()
    {
        var angles = new RingHouses([], 20.0, 285.0).ToAngles(DrawingTypes.SignBased, RadixAsc, [])!;

        Assert.That(angles.Cusps, Is.Empty);
        Assert.That(angles.Ascendant, Is.EqualTo(10.0).Within(Delta));
    }

    [TestCase(DrawingTypes.SignBased, true)]
    [TestCase(DrawingTypes.HouseBased, true)]
    [TestCase(DrawingTypes.French, true)]
    [TestCase(DrawingTypes.Ring, true)]
    [TestCase(DrawingTypes.Dial90, false)]
    [Apartment(ApartmentState.STA)]
    public void Canvas_DrawsRingHousesExceptOnDials(DrawingTypes type, bool drawn)
    {
        var differs = !Render(type, Houses).SequenceEqual(Render(type, null));

        Assert.That(differs, Is.EqualTo(drawn));
    }

    private static byte[] Render(DrawingTypes type, RingHouses? houses)
    {
        const int size = 600;
        var canvas = new DualWheelCanvas
        {
            DrawingType = type,
            RadixData   = new WheelPlotData(RadixAsc, 10.0, RadixCusps, [], true, []),
            RingHouses  = houses
        };
        canvas.Measure(new Size(size, size));
        canvas.Arrange(new Rect(0, 0, size, size));
        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(canvas);
        var pixels = new byte[size * size * 4];
        bitmap.CopyPixels(pixels, size * 4, 0);
        return pixels;
    }
}
