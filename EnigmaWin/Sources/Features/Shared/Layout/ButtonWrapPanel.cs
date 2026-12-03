// ButtonWrapPanel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace EnigmaWin.Sources.Features.Shared.Layout;

/// <summary>
/// Horizontal wrap panel for rows of buttons. Works like a horizontal <see cref="WrapPanel"/>, but when the
/// buttons do not fit on one line, a small vertical space (<see cref="RowSpacing"/>) is kept between the lines,
/// so two rows of buttons never touch each other.
/// </summary>
public sealed class ButtonWrapPanel : Panel
{
    /// <summary>Default vertical space between two lines of buttons.</summary>
    public const double DefaultRowSpacing = 6.0;

    public static readonly DependencyProperty RowSpacingProperty = DependencyProperty.Register(
        nameof(RowSpacing), typeof(double), typeof(ButtonWrapPanel),
        new FrameworkPropertyMetadata(DefaultRowSpacing, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Vertical space between two lines.</summary>
    public double RowSpacing
    {
        get => (double)GetValue(RowSpacingProperty);
        set => SetValue(RowSpacingProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var childConstraint = new Size(availableSize.Width, double.PositiveInfinity);
        foreach (UIElement child in InternalChildren)
            child?.Measure(childConstraint);

        var lines = BuildLines(availableSize.Width);
        double width = 0, height = 0;
        foreach (var line in lines)
        {
            width = Math.Max(width, line.Width);
            height += line.Height;
        }
        height += RowSpacing * Math.Max(0, lines.Count - 1);
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var lines = BuildLines(finalSize.Width);
        double y = 0;
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            double x = 0;
            for (var c = line.First; c < line.First + line.Count; c++)
            {
                var child = InternalChildren[c];
                if (child is null) continue;
                var w = child.DesiredSize.Width;
                child.Arrange(new Rect(x, y, w, line.Height));
                x += w;
            }
            y += line.Height + (i < lines.Count - 1 ? RowSpacing : 0);
        }
        return finalSize;
    }

    private readonly record struct Line(int First, int Count, double Width, double Height);

    /// <summary>Divides the children over lines. Collapsed children (zero size) never start a new line.</summary>
    private List<Line> BuildLines(double availableWidth)
    {
        var lines = new List<Line>();
        int first = 0, count = 0;
        double lineWidth = 0, lineHeight = 0;

        for (var i = 0; i < InternalChildren.Count; i++)
        {
            var size = InternalChildren[i]?.DesiredSize ?? new Size();
            var wraps = lineWidth > 0 && size.Width > 0 && lineWidth + size.Width > availableWidth + 0.5;
            if (wraps)
            {
                lines.Add(new Line(first, count, lineWidth, lineHeight));
                first = i; count = 0; lineWidth = 0; lineHeight = 0;
            }
            count++;
            lineWidth += size.Width;
            lineHeight = Math.Max(lineHeight, size.Height);
        }
        if (count > 0) lines.Add(new Line(first, count, lineWidth, lineHeight));
        return lines;
    }
}
