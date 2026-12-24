// HelpWindow.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Windows;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using Microsoft.Extensions.DependencyInjection;

namespace EnigmaWin.Sources.Features.Shared.UI;

/// <summary>Shows the help text of a screen. Mirrors WheelHelpSheet in the Apple version.</summary>
public partial class HelpWindow : Window
{
    public HelpWindow(IRosetta rosetta, RbFile file, string textKey)
    {
        InitializeComponent();
        Title               = rosetta.GetText(RbFile.Localizable, "help.title");
        CloseButton.Content = rosetta.GetText(RbFile.Localizable, "help.close");
        HelpTextBlock.Text  = rosetta.GetText(file, textKey);
    }

    /// <summary>Opens the help as a dialog on top of the window that contains <paramref name="screen"/>.</summary>
    public static void ShowFor(DependencyObject screen, RbFile file, string textKey)
    {
        var rosetta = ((App)Application.Current).Services.GetRequiredService<IRosetta>();
        new HelpWindow(rosetta, file, textKey) { Owner = GetWindow(screen) }.ShowDialog();
    }

    private void OnCloseClicked(object sender, RoutedEventArgs e) => Close();
}
