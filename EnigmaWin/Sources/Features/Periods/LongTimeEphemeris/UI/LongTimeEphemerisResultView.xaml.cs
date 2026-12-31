// LongTimeEphemerisResultView.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Features.Shared.UI;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;

namespace EnigmaWin.Sources.Features.Periods.LongTimeEphemeris.UI;

public partial class LongTimeEphemerisResultView : UserControl
{
    private LongTimeEphemerisResultViewModel? _vm;

    public LongTimeEphemerisResultView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_vm is not null)
            _vm.PropertyChanged -= OnVmPropertyChanged;

        _vm = DataContext as LongTimeEphemerisResultViewModel;

        if (_vm is not null)
            _vm.PropertyChanged += OnVmPropertyChanged;

        RebuildGrid();
    }

    private void OnHelpClicked(object sender, RoutedEventArgs e)
    {
        var rosetta = ((App)Application.Current).Services.GetRequiredService<IRosetta>();
        new LongTimeEphemerisHelpWindow(rosetta, "view.ltephemeris.help.results") { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LongTimeEphemerisResultViewModel.Columns) or nameof(LongTimeEphemerisResultViewModel.TableRows))
            RebuildGrid();
    }

    private void RebuildGrid()
    {
        ResultsGrid.Columns.Clear();
        ResultsGrid.ItemsSource = null;
        if (_vm is null || !_vm.HasResults) return;

        ResultsGrid.Columns.Add(new DataGridTextColumn
        {
            Header  = _vm.LabelDateHeader,
            Binding = new System.Windows.Data.Binding(nameof(LongTimeEphemerisDisplayRow.DateTimeText)),
            ElementStyle = CellStyle(TextAlignment.Left),
            HeaderStyle  = HeaderStyle(HorizontalAlignment.Left)
        });

        foreach (var factor in _vm.Columns)
        {
            ResultsGrid.Columns.Add(new DataGridTextColumn
            {
                Header  = _vm.ColumnHeader(factor),
                Binding = new System.Windows.Data.Binding($"Cells[{factor}]"),
                ElementStyle = CellStyle(TextAlignment.Right),
                HeaderStyle  = HeaderStyle(HorizontalAlignment.Right)
            });
        }

        ResultsGrid.ItemsSource = _vm.TableRows;
    }

    /// <summary>White space at the left and right side of the cells and the headers, so that the columns do not run together.</summary>
    private const double ColumnPadding = 12;

    private static Style CellStyle(TextAlignment alignment)
    {
        var style = new Style(typeof(TextBlock));
        style.Setters.Add(new Setter(TextBlock.TextAlignmentProperty, alignment));
        style.Setters.Add(new Setter(MarginProperty, new Thickness(ColumnPadding, 2, ColumnPadding, 2)));
        return style;
    }

    private Style HeaderStyle(HorizontalAlignment alignment)
    {
        var style = new Style(typeof(DataGridColumnHeader), TryFindResource(typeof(DataGridColumnHeader)) as Style);
        style.Setters.Add(new Setter(HorizontalContentAlignmentProperty, alignment));
        style.Setters.Add(new Setter(PaddingProperty, new Thickness(ColumnPadding, 4, ColumnPadding, 4)));
        return style;
    }

    // ── CSV export ────────────────────────────────────────────────────────────

    private void OnExportCsvClick(object sender, RoutedEventArgs e)
    {
        if (_vm is null || !_vm.HasResults) return;
        var dlg = new SaveFileDialog
        {
            Title      = _vm.LabelExportCsv,
            FileName   = FileDialogTexts.FileName(RbFile.LongTimeEphemeris, "view.ltephemeris.title") + ".csv",
            Filter     = FileDialogTexts.CsvOrAll,
            DefaultExt = ".csv"
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;

        var sb = new StringBuilder();
        var headerFields = new[] { _vm.LabelDateHeader }.Concat(_vm.Columns.Select(_vm.ColumnHeader));
        sb.AppendLine(CsvLine(headerFields));

        foreach (var row in _vm.TableRows)
        {
            var fields = new[] { row.DateTimeText }.Concat(_vm.Columns.Select(f => row.Cells.GetValueOrDefault(f, string.Empty)));
            sb.AppendLine(CsvLine(fields));
        }

        File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
    }

    private static string CsvLine(IEnumerable<string> fields) =>
        string.Join(",", fields.Select(f => "\"" + f.Replace("\"", "\"\"") + "\""));
}
