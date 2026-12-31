// BlaCountsSection.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Shared.Charts;
using ScottPlot.WPF;

namespace EnigmaWin.Sources.Features.BlaSchema.UI;

public partial class BlaCountsSection : UserControl
{
    private readonly WpfPlot _elementsPlot = new();
    private readonly WpfPlot _crossesPlot = new();
    private readonly WpfPlot _quadrantsPlot = new();
    private readonly WpfPlot _decanatesPlot = new();
    private BlaSchemaViewModel? _vm;

    public BlaCountsSection()
    {
        InitializeComponent();
        ElementsPiePanel.Children.Add(_elementsPlot);
        CrossesPiePanel.Children.Add(_crossesPlot);
        QuadrantsPiePanel.Children.Add(_quadrantsPlot);
        DecanatesPiePanel.Children.Add(_decanatesPlot);
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_vm is not null) _vm.PropertyChanged -= OnVmPropertyChanged;
        _vm = DataContext as BlaSchemaViewModel;
        if (_vm is not null) _vm.PropertyChanged += OnVmPropertyChanged;
        RenderPies();
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(BlaSchemaViewModel.HasData) or nameof(BlaSchemaViewModel.ResultsVersion)) RenderPies();
    }

    private void RenderPies()
    {
        if (_vm is null || !_vm.HasData)
        {
            PieChartHelper.Render(_elementsPlot, ElementsLegendPanel, []);
            PieChartHelper.Render(_crossesPlot, CrossesLegendPanel, []);
            PieChartHelper.Render(_quadrantsPlot, QuadrantsLegendPanel, []);
            PieChartHelper.RenderWithColors(_decanatesPlot, DecanatesLegendPanel, []);
            return;
        }

        PieChartHelper.Render(_elementsPlot, ElementsLegendPanel, _vm.ElementsCounts.Select(r => (r.Name, (double)r.Total)).ToList());
        PieChartHelper.Render(_crossesPlot, CrossesLegendPanel, _vm.CrossesCounts.Select(r => (r.Name, (double)r.Total)).ToList());
        PieChartHelper.Render(_quadrantsPlot, QuadrantsLegendPanel, _vm.QuadrantCounts.Select(r => (r.Name, (double)r.Count)).ToList());
        PieChartHelper.RenderWithColors(_decanatesPlot, DecanatesLegendPanel,
            _vm.DecanateCounts.Select(r => (r.RulerName, (double)r.Count, DecanateRulerColor(r.Ruler))).ToList());
    }

    /// <summary>Traditional planetary color per decanate ruler, as in EnigmaApl's BlaSchemaLabels.decanateRulerColor.</summary>
    internal static Color DecanateRulerColor(Factors ruler) => ruler switch
    {
        Factors.Mars => Colors.Red,
        Factors.Sun => Colors.Gold,
        Factors.Venus => Colors.Green,
        Factors.Mercury => Colors.Orange,
        Factors.Moon => Colors.Gray,
        Factors.Saturn => Colors.SaddleBrown,
        Factors.Jupiter => Colors.RoyalBlue,
        _ => Colors.DarkGray
    };
}
