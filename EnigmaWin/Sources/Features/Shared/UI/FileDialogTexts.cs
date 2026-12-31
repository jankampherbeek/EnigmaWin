// FileDialogTexts.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Linq;
using System.Windows;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using Microsoft.Extensions.DependencyInjection;

namespace EnigmaWin.Sources.Features.Shared.UI;

/// <summary>Localized titles, file types and default file names for the dialogs to save a file.</summary>
public static class FileDialogTexts
{
    public static string ExportChartTitle => Rosetta.GetText(RbFile.ChartWheel, "view.chartwheel.export.title");

    public static string PngOrPdf => Filter(Rosetta, "png", "pdf");
    public static string Png      => Filter(Rosetta, "png");
    public static string Pdf      => Filter(Rosetta, "pdf");
    public static string Csv      => Filter(Rosetta, "csv");
    public static string CsvOrAll => Filter(Rosetta, "csv", AllFiles);

    private const string AllFiles = "*";

    private static IRosetta Rosetta => ((App)Application.Current).Services.GetRequiredService<IRosetta>();

    /// <summary>Filter for a file dialog, with a localized description per extension ("*" for all files).</summary>
    public static string Filter(IRosetta rosetta, params string[] extensions) =>
        string.Join("|", extensions.Select(extension =>
        {
            var key = extension == AllFiles ? "shared.file.all" : $"shared.file.{extension}";
            return $"{rosetta.GetText(RbFile.Localizable, key)} (*.{extension})|*.{extension}";
        }));

    /// <summary>Default file name without extension: the localized name of the screen, followed by the exported part.</summary>
    public static string FileName(RbFile file, string titleKey, string? partKey = null) =>
        AnalysisExportName.BaseName(Rosetta.GetText(file, titleKey),
            partKey is null ? string.Empty : Rosetta.GetText(file, partKey));
}
