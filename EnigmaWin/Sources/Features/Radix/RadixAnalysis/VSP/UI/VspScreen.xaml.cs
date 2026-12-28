// VspScreen.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using EnigmaWin.Sources.Features.ChartDrawing;
using Microsoft.Win32;
using EnigmaWin.Sources.Features.Shared.UI;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.VSP.UI;

public partial class VspScreen : UserControl
{
    public VspScreen()
    {
        InitializeComponent();
    }

    private void OnExportClicked(object sender, RoutedEventArgs e)
    {
        if (DataContext is not VspViewModel vm || !vm.HasData) return;

        var dlg = new SaveFileDialog
        {
            Title      = vm.LabelExport,
            Filter     = "PNG Image (*.png)|*.png|PDF Document (*.pdf)|*.pdf",
            DefaultExt = ".png"
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;

        var path      = dlg.FileName;
        var isPdf     = path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);
        var positions = vm.VspPositions.ToList();

        var caption = ChartCaption.FromSession();
        if (isPdf)
            WheelExportService.ExportVspToPdfAsync(vm.PlotData, positions, vm.HeadLongitude,
                vm.OriginalAscLongitude, vm.DrawingType, vm.Theme, path, caption);
        else
            WheelExportService.ExportVspToPngAsync(vm.PlotData, positions, vm.HeadLongitude,
                vm.OriginalAscLongitude, vm.DrawingType, vm.Theme, path, caption);
    }
}
