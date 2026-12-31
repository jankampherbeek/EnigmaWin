// ProgressiveCalendarAspectSelectionWindow.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Shared.Conversion;

namespace EnigmaWin.Sources.Features.Progressive.ProgressiveCalendar.UI;

public partial class ProgressiveCalendarAspectSelectionWindow : Window
{
    private sealed class AspectItem
    {
        public string Label { get; }
        public Aspects Aspect { get; }
        public bool IsSelected { get; set; }
        public AspectItem(Aspects a, string name, bool selected)
        {
            Aspect = a;
            Label = $"{name} ({DecimalFormat.Trimmed(a.Angle(), 2)}°)";
            IsSelected = selected;
        }
    }

    private readonly List<AspectItem> _items;

    public Aspects[] SelectedAspects { get; private set; } = [];

    public ProgressiveCalendarAspectSelectionWindow(
        IRosetta rosetta, string title, string promptText, string okLabel, string cancelLabel, IReadOnlyList<Aspects> currentSelection)
    {
        InitializeComponent();
        Title = title;
        PromptText.Text = promptText;
        OkButton.Content = okLabel;
        CancelButton.Content = cancelLabel;

        var selected = new HashSet<Aspects>(currentSelection);
        _items = Enum.GetValues<Aspects>().Select(a => new AspectItem(
            a, rosetta.GetText(RbFile.Localizable, a.LocalizedName()), selected.Contains(a))).ToList();
        AspectList.ItemsSource = _items;
    }

    private void OnOkClicked(object sender, RoutedEventArgs e)
    {
        SelectedAspects = _items.Where(x => x.IsSelected).Select(x => x.Aspect).ToArray();
        DialogResult = true;
    }

    private void OnCancelClicked(object sender, RoutedEventArgs e) => DialogResult = false;
}
