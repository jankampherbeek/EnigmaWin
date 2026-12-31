// EventRow.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Shared.Conversion;

namespace EnigmaWin.Sources.Features.Progressive.Events.UI;

/// <summary>Flattened row object for the events table.</summary>
public sealed class EventRow
{
    public ChartEvent Event { get; }
    public bool IsOddRow { get; }
    public bool IsSelected { get; }
    public string Title { get; }
    public string DisplayDateTime { get; }
    public string DisplayLocation { get; }
    public string LabelSelect { get; }
    public string LabelEdit { get; }
    public string LabelDelete { get; }

    public EventRow(ChartEvent chartEvent, int index, bool isSelected,
        string labelSelect, string labelEdit, string labelDelete, IRosetta rosetta)
    {
        Event           = chartEvent;
        IsOddRow        = index % 2 != 0;
        IsSelected      = isSelected;
        Title           = chartEvent.Title;
        DisplayDateTime = chartEvent.OriginalInput is { } input
            ? StoredDateText.Localized(input, rosetta)
            : DecimalFormat.Fixed(chartEvent.JulianDate, 4);
        DisplayLocation = chartEvent.PlaceName ?? "–";
        LabelSelect     = labelSelect;
        LabelEdit       = labelEdit;
        LabelDelete     = labelDelete;
    }
}
