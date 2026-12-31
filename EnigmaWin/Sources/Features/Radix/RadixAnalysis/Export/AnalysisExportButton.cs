// AnalysisExportButton.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Windows;
using System.Windows.Controls;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using Microsoft.Extensions.DependencyInjection;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;

/// <summary>Button for the export of an analysis, with the same icon and tooltip in all analyses.</summary>
public sealed class AnalysisExportButton : Button
{
    public AnalysisExportButton()
    {
        SetResourceReference(StyleProperty, "ExportButton");
        Loaded += (_, _) =>
        {
            if ((Application.Current as App)?.Services.GetService<IRosetta>() is { } rosetta)
                ToolTip = rosetta.GetText(RbFile.RadixAnalysis, "analysis.export.button");
        };
    }
}
