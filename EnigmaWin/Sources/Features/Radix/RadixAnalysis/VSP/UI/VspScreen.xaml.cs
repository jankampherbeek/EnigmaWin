// VspScreen.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Linq;
using System.Windows;
using System.Windows.Controls;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.VSP.UI;

public partial class VspScreen : UserControl
{
    public VspScreen()
    {
        InitializeComponent();
    }

    private void OnExportClicked(object sender, RoutedEventArgs e)
    {
        if (DataContext is not VspViewModel vm) return;
        AnalysisExporter.Export(this, documents => documents.Vsp(vm));
    }
}
