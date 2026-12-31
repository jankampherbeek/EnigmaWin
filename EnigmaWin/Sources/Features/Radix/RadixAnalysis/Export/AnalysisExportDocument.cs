// AnalysisExportDocument.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Windows;
using EnigmaWin.Sources.Features.Shared.UI;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;

/// <summary>Contents of the export of an analysis: figures and tables, below the title, the name of the horoscope and the
/// calculation settings. Independent of the file format.</summary>
/// <param name="Analysis">Localized name of the analysis, for the file name.</param>
/// <param name="Part">Localized name of the exported part, such as a tab; empty if the analysis has no parts.</param>
/// <param name="Details">Settings of the analysis itself, such as a harmonic number; empty lines are skipped.</param>
public sealed record AnalysisExportDocument(
    string Analysis,
    string Part,
    string Title,
    ChartCaption Caption,
    IReadOnlyList<string> Details,
    IReadOnlyList<ExportSection> Sections)
{
    /// <summary>Default file name, without extension.</summary>
    public string BaseName => AnalysisExportName.BaseName(Analysis, Part);
}

/// <param name="Heading">Text above the section; empty for no heading.</param>
public abstract record ExportSection(string Heading);

/// <summary>A drawing, rendered off-screen so the one on the screen is not affected.</summary>
/// <param name="Create">Creates a new element that draws the figure.</param>
/// <param name="Width">Width for the layout of the element; NaN for its natural width.</param>
/// <param name="Height">Height for the layout of the element; NaN for its natural height.</param>
/// <param name="DisplayWidth">Maximum width in the export, in points; NaN for the size of the element itself.</param>
public sealed record ExportFigure(
    string Heading, Func<FrameworkElement> Create,
    double Width = double.NaN, double Height = double.NaN, double DisplayWidth = double.NaN) : ExportSection(Heading);

/// <summary>A table. The cells can contain both text and astrological glyphs.</summary>
public sealed record ExportTable(
    string Heading, IReadOnlyList<ExportColumn> Columns, IReadOnlyList<IReadOnlyList<string>> Rows) : ExportSection(Heading)
{
    public bool HasHeader
    {
        get
        {
            foreach (var column in Columns)
                if (column.Header.Length > 0) return true;
            return false;
        }
    }
}

public sealed record ExportColumn(string Header, ExportAlign Align = ExportAlign.Left);

public enum ExportAlign { Left, Center, Right }
