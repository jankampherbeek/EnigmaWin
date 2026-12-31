// AltZodiacStartScreen.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Windows;
using System.Windows.Controls;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.AltZodiacStart.UI;

public partial class AltZodiacStartScreen : UserControl
{
    private const int ExportSize = 1200;

    public AltZodiacStartScreen()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            if (DataContext is AltZodiacStartViewModel vm)
                vm.Refresh();
        };
    }

    private void OnFactsheetClicked(object sender, RoutedEventArgs e)
    {
        var rosetta = ((App)Application.Current).Services.GetRequiredService<IRosetta>();
        new AltZodiacStartFactsheetWindow(rosetta) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private void OnHelpClicked(object sender, RoutedEventArgs e)
    {
        var rosetta = ((App)Application.Current).Services.GetRequiredService<IRosetta>();
        new AltZodiacStartHelpWindow(rosetta, "altzodiacstart.help") { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private void OnExportClicked(object sender, RoutedEventArgs e)
    {
        if (DataContext is not AltZodiacStartViewModel vm) return;
        AnalysisExporter.Export(this, documents => documents.AltZodiacStart(vm));
    }
}
