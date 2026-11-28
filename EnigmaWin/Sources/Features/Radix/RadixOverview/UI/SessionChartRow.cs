// SessionChartRow.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using EnigmaWin.Sources.Domain;

namespace EnigmaWin.Sources.Features.Radix.RadixOverview.UI;

public sealed class SessionChartRow
{
    public Guid       Id               { get; }
    public string     Name             { get; }
    public string     DisplayJulianDay { get; }
    public string     LabelSelect      { get; }
    public string     LabelEdit        { get; }
    public string     LabelDelete      { get; }
    public string     LabelSave        { get; }
    /// <summary>True when the chart is stored in the database: it gets 'Edit' and 'Delete', otherwise 'Save'.</summary>
    public bool       IsStored         { get; }
    public bool       IsNotStored      => !IsStored;
    public NamedChart NamedChart       { get; }
    public bool       IsSelected       { get; }

    public SessionChartRow(NamedChart namedChart, string labelSelect, string labelEdit, string labelDelete, string labelSave,
                           bool isStored, bool isSelected)
    {
        NamedChart       = namedChart;
        Id               = namedChart.Id;
        Name             = namedChart.Name;
        DisplayJulianDay = RadixOverviewModel.FormattedJulianDay(namedChart.Chart.JulianDay);
        LabelSelect      = labelSelect;
        LabelEdit        = labelEdit;
        LabelDelete      = labelDelete;
        LabelSave        = labelSave;
        IsStored         = isStored;
        IsSelected       = isSelected;
    }
}
