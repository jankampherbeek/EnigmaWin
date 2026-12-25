// FactsheetWindow.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.IO;
using System.Linq;
using System.Windows;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using Microsoft.Extensions.DependencyInjection;

namespace EnigmaWin.Sources.Features.Shared.UI;

/// <summary>Shows a factsheet (PDF) in the language of the UI. Mirrors FactsheetButton in the Apple version.</summary>
public partial class FactsheetWindow : Window
{
    public FactsheetWindow(IRosetta rosetta, string baseName)
    {
        InitializeComponent();
        Title               = rosetta.GetText(RbFile.Localizable, "shared.btn.factsheet");
        CloseButton.Content = rosetta.GetText(RbFile.Localizable, "help.close");

        var pdfPath = PdfPath(baseName, rosetta.GetLanguage());
        Loaded += (_, _) => InitializeWebViewAsync(pdfPath, rosetta);
    }

    /// <summary>Opens the factsheet as a dialog on top of the window that contains <paramref name="screen"/>.</summary>
    /// <param name="screen">The screen with the factsheet button.</param>
    /// <param name="baseName">Name of the PDF file without language code and extension, e.g. "waves".</param>
    public static void ShowFor(DependencyObject screen, string baseName)
    {
        var rosetta = ((App)Application.Current).Services.GetRequiredService<IRosetta>();
        new FactsheetWindow(rosetta, baseName) { Owner = GetWindow(screen) }.ShowDialog();
    }

    /// <summary>Path of the factsheet for the language, or of the English version if there is none.</summary>
    public static string PdfPath(string baseName, string language)
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Resources", "FactSheets");
        // The language code follows a hyphen or an underscore.
        return new[] { language == "de" ? "ge" : language, "en" }
            .SelectMany(code => new[] { "-", "_" }.Select(s => Path.Combine(folder, $"{baseName}{s}{code}.pdf")))
            .FirstOrDefault(File.Exists) ?? Path.Combine(folder, $"{baseName}-en.pdf");
    }

    private async void InitializeWebViewAsync(string pdfPath, IRosetta rosetta)
    {
        if (await WebView2Setup.EnsureInitializedAsync(WebViewControl, rosetta))
            WebViewControl.Source = new Uri(pdfPath);
    }

    private void OnCloseClicked(object sender, RoutedEventArgs e) => Close();
}
