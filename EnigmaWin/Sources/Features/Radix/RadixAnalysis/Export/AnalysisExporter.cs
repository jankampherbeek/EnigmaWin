// AnalysisExporter.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.IO;
using System.Windows;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using Serilog;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;

/// <summary>Exports an analysis as PNG or PDF: the figures and the tables together.</summary>
public static class AnalysisExporter
{
    private const string PdfExtension = ".pdf";

    public static byte[] ToPng(AnalysisExportDocument document)
    {
        var surface = new ImageExportSurface();
        var height  = AnalysisExportLayout.Draw(document, surface);
        return surface.ToPng(AnalysisExportLayout.PageWidth, height);
    }

    public static byte[] ToPdf(AnalysisExportDocument document)
    {
        using var surface = new PdfExportSurface(AnalysisExportLayout.PageWidth, AnalysisExportLayout.PageHeight, document.Title);
        AnalysisExportLayout.Draw(document, surface);
        return surface.ToPdf();
    }

    /// <summary>Asks for a file and a format, and exports the document.</summary>
    /// <param name="source">The element with the export button, for the owner of the dialog.</param>
    /// <param name="createDocument">Creates the contents from the texts in the current language.</param>
    public static void Export(DependencyObject source, Func<AnalysisExportDocuments, AnalysisExportDocument> createDocument)
    {
        var rosetta = ((App)Application.Current).Services.GetRequiredService<IRosetta>();
        var owner   = Window.GetWindow(source);
        var name    = "";
        try
        {
            var document = createDocument(new AnalysisExportDocuments(rosetta));
            name = document.BaseName;
            var dialog = new SaveFileDialog
            {
                Title        = DialogTitle(rosetta, name),
                FileName     = name,
                Filter       = "PNG (*.png)|*.png|PDF (*.pdf)|*.pdf",
                DefaultExt   = ".png",
                AddExtension = true
            };
            if (dialog.ShowDialog(owner) != true) return;

            var isPdf = dialog.FileName.EndsWith(PdfExtension, StringComparison.OrdinalIgnoreCase);
            File.WriteAllBytes(dialog.FileName, isPdf ? ToPdf(document) : ToPng(document));
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Export of an analysis failed.");
            var message = Text("analysis.export.failed");
            var title   = DialogTitle(rosetta, name);
            if (owner is null) MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
            else MessageBox.Show(owner, message, title, MessageBoxButton.OK, MessageBoxImage.Error);
        }

        string Text(string key) => rosetta.GetText(RbFile.RadixAnalysis, key);
    }

    /// <summary>Title of the dialogs, with the name of the export.</summary>
    /// <param name="name">Default file name of the export; empty if it is not known.</param>
    public static string DialogTitle(IRosetta rosetta, string name) =>
        string.Format(rosetta.GetText(RbFile.RadixAnalysis, "analysis.export.title"), name).Trim();
}
