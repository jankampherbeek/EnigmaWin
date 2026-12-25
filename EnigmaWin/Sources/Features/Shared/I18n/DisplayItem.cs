// DisplayItem.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;

namespace EnigmaWin.Sources.Features.Shared.I18n;

/// <summary>Wraps an enum value with its localized display text for use in UI pickers.</summary>
public sealed record DisplayItem<T>(T Value, string DisplayText)
{
    public override string ToString() => DisplayText;
}

/// <summary>Creates the items for a picker from enum values and a function that gives the localized name.</summary>
public static class DisplayItems
{
    public static IReadOnlyList<DisplayItem<T>> From<T>(IEnumerable<T> values, Func<T, string> name) =>
        values.Select(value => new DisplayItem<T>(value, name(value))).ToList();

    /// <summary>Items for all values of the enum.</summary>
    public static IReadOnlyList<DisplayItem<T>> All<T>(Func<T, string> name) where T : struct, Enum =>
        From(Enum.GetValues<T>(), name);
}
