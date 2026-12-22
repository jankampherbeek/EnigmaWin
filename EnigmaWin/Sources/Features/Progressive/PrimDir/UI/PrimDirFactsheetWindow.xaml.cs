// PrimDirFactsheetWindow.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.IO;
using System.Windows;
using EnigmaWin.Sources.Features.Shared;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Progressive.PrimDir.UI;

public partial class PrimDirFactsheetWindow : Window
{
    public PrimDirFactsheetWindow(IRosetta rosetta)
    {
        Title = rosetta.GetText(RbFile.PrimDir, "view.primdir.factsheet.title");
        InitializeComponent();
        CloseButton.Content = rosetta.GetText(RbFile.PrimDir, "view.primdir.help.close");
        LoadPdf(rosetta);
    }

    private void LoadPdf(IRosetta rosetta)
    {
        var langCode = rosetta.GetLanguage();
        var fileCode = langCode == "de" ? "ge" : langCode;
        var pdfPath  = Path.Combine(
            AppContext.BaseDirectory,
            "Resources", "FactSheets", $"primdir_{fileCode}.pdf");

        if (!File.Exists(pdfPath))
            pdfPath = Path.Combine(
                AppContext.BaseDirectory,
                "Resources", "FactSheets", "primdir_en.pdf");

        if (File.Exists(pdfPath))
            Loaded += (_, _) => InitializeWebViewAsync(pdfPath, rosetta);
    }

    private async void InitializeWebViewAsync(string pdfPath, IRosetta rosetta)
    {
        if (await WebView2Setup.EnsureInitializedAsync(WebViewControl, rosetta))
            WebViewControl.Source = new Uri($"file:///{pdfPath.Replace('\\', '/')}");
    }

    private void OnCloseClicked(object sender, RoutedEventArgs e) => Close();
}
