// AstronomicalCyclesScreen.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Windows;
using System.Windows.Controls;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Shared.UI;

namespace EnigmaWin.Sources.Features.Periods.CyclesAstronomical.UI;

public partial class AstronomicalCyclesScreen : UserControl
{
    public AstronomicalCyclesScreen() => InitializeComponent();

    private void OnHelpClicked(object sender, RoutedEventArgs e) =>
        HelpWindow.ShowFor(this, RbFile.Localizable, "view.astrocycles.help");
}
