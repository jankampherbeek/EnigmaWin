// SynastrySessionRow.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Domain;

namespace EnigmaWin.Sources.Features.Synastry.UI;

/// <summary>A chart from the current chart session, shown in the Synastry input screen for quick selection.</summary>
public sealed record SynastrySessionRow(NamedChart Chart, bool IsSelected)
{
    public string Name       => Chart.Name;
    public string StatusIcon => IsSelected ? "✓" : "+";
    public double RowOpacity => IsSelected ? 0.5 : 1.0;
}
