// PreNatalAspectSelectionWindow.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using EnigmaWin.Sources.Domain;

namespace EnigmaWin.Sources.Features.Progressive.PreNatal.UI;

public partial class PreNatalAspectSelectionWindow : Window
{
    private sealed class AspectItem
    {
        public string  Label      { get; }
        public Aspects Aspect     { get; }
        public bool    IsSelected { get; set; }
        public AspectItem(Aspects a, string label, bool selected) { Aspect = a; Label = label; IsSelected = selected; }
    }

    private readonly List<AspectItem> _items;

    public Aspects[] SelectedAspects { get; private set; } = [];

    public PreNatalAspectSelectionWindow(IRosetta rosetta, Aspects[] currentSelection)
    {
        InitializeComponent();
        Title                = rosetta.GetText(RbFile.PreNatal, "view.prenatal.aspectsel.title");
        OkButton.Content     = rosetta.GetText(RbFile.Localizable, "shared.btn.ok");
        CancelButton.Content = rosetta.GetText(RbFile.Localizable, "cancel");

        var selected = new HashSet<Aspects>(currentSelection);
        _items = Enum.GetValues<Aspects>()
            .Select(a => new AspectItem(a, rosetta.GetText(RbFile.Localizable, a.LocalizedName()), selected.Contains(a)))
            .ToList();
        AspectList.ItemsSource = _items;
    }

    private void OnOkClicked(object sender, RoutedEventArgs e)
    {
        SelectedAspects = _items.Where(x => x.IsSelected).Select(x => x.Aspect).ToArray();
        DialogResult = true;
    }

    private void OnCancelClicked(object sender, RoutedEventArgs e) => DialogResult = false;
}
