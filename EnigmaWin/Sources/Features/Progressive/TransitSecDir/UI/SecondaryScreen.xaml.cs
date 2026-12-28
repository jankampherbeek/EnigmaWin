// SecondaryScreen.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Windows;
using System.Windows.Controls;
using EnigmaWin.Sources.Features.ChartDrawing;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using EnigmaWin.Sources.Features.Shared.UI;

namespace EnigmaWin.Sources.Features.Progressive.TransitSecDir.UI;

public partial class SecondaryScreen : UserControl
{
    public SecondaryScreen()
    {
        InitializeComponent();
    }

    private void OnFactsheetClicked(object sender, RoutedEventArgs e)
    {
        var rosetta = ((App)Application.Current).Services.GetRequiredService<IRosetta>();
        new SecondaryFactsheetWindow(rosetta) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private void OnHelpClicked(object sender, RoutedEventArgs e)
    {
        var rosetta = ((App)Application.Current).Services.GetRequiredService<IRosetta>();
        new SecondaryHelpWindow(rosetta, "view.secondaryresults.help") { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private void OnExportClicked(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SecondaryViewModel vm) return;

        var dlg = new SaveFileDialog
        {
            Title      = "Export chart",
            Filter     = "PNG Image (*.png)|*.png|PDF Document (*.pdf)|*.pdf",
            DefaultExt = ".png"
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;

        var filePath = dlg.FileName;
        var isPdf    = filePath.EndsWith(".pdf", System.StringComparison.OrdinalIgnoreCase);

        var caption = ChartCaption.FromSession();
        if (isPdf)
            WheelExportService.ExportDualWheelToPdfAsync(vm.RadixPlotData, vm.TransitPlotItems, vm.Theme, vm.ShowAspects, filePath, caption, drawingType: vm.DrawingType, ringCuspLongitudes: vm.SecondaryCuspLongitudes);
        else
            WheelExportService.ExportDualWheelToPngAsync(vm.RadixPlotData, vm.TransitPlotItems, vm.Theme, vm.ShowAspects, filePath, caption, drawingType: vm.DrawingType, ringCuspLongitudes: vm.SecondaryCuspLongitudes);
    }
}
