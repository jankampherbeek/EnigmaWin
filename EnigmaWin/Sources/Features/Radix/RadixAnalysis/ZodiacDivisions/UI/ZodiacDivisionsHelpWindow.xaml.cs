// ZodiacDivisionsHelpWindow.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Windows;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.ZodiacDivisions.UI;

public partial class ZodiacDivisionsHelpWindow : Window
{
    public IReadOnlyList<string> HelpParagraphs { get; }
    public string LabelClose { get; }

    /// <param name="helpKey">Key of the help text: for the results or for the input.</param>
    public ZodiacDivisionsHelpWindow(IRosetta rosetta, string helpKey = "zodiacdivisions.help")
    {
        var raw = rosetta.GetText(RbFile.RadixZodiacDivisions, helpKey);
        HelpParagraphs = raw.Split(["\n\n"], StringSplitOptions.RemoveEmptyEntries);
        LabelClose     = rosetta.GetText(RbFile.RadixZodiacDivisions, "zodiacdivisions.help.close");
        Title          = rosetta.GetText(RbFile.RadixZodiacDivisions, "zodiacdivisions.help.title");
        InitializeComponent();
        DataContext = this;
    }

    private void OnCloseClicked(object sender, RoutedEventArgs e) => Close();
}
