// DecimalConverter.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using EnigmaWin.Sources.Features.Shared.Conversion;

namespace EnigmaWin.Sources.Features.Shared.Converters;

/// <summary>
/// Shows a double with a fixed number of decimals, using the decimal separator of the UI language (see <see cref="DecimalFormat"/>).
/// ConverterParameter = number of decimals (default 2). ConvertBack accepts both a point and a comma.
/// </summary>
public sealed class DecimalConverter : IValueConverter
{
    public static readonly DecimalConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null) return string.Empty;
        try
        {
            var number = System.Convert.ToDouble(value, CultureInfo.InvariantCulture);
            return DecimalFormat.Fixed(number, Decimals(parameter));
        }
        catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException)
        {
            return value.ToString() ?? string.Empty;
        }
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        DecimalFormat.TryParse(value as string, out var number) ? number : DependencyProperty.UnsetValue;

    private static int Decimals(object? parameter) =>
        parameter is not null && int.TryParse(parameter.ToString(), out var decimals) ? decimals : 2;
}
