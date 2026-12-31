// RadixPositionsViewModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Radix.RadixPositions.UI;

public sealed class RadixPositionsViewModel : INotifyPropertyChanged
{
    private readonly RadixPositionsModel _model = new();
    private readonly IRosetta _rosetta;
    private readonly IConfigContext? _configContext;
    private bool _hasData;

    public RadixPositionsViewModel(IRosetta rosetta, IConfigContext? configContext = null)
    {
        _rosetta = rosetta;
        _configContext = configContext;
    }

    public ObservableCollection<RadixPositionsModel.PlanetPositionRow> PlanetRows { get; } = [];
    public ObservableCollection<RadixPositionsModel.CuspPositionRow> CuspRows { get; } = [];
    public bool HasData
    {
        get => _hasData;
        private set
        {
            if (_hasData == value) return;
            _hasData = value;
            OnPropertyChanged(nameof(HasData));
            OnPropertyChanged(nameof(HasNoData));
        }
    }

    public bool HasNoData => !HasData;

    public string LabelLength         => _rosetta.GetText(RbFile.RadixPositions, "positions.header.length");
    public string LabelSpeed          => _rosetta.GetText(RbFile.RadixPositions, "positions.header.speed");
    public string LabelLatitude       => _rosetta.GetText(RbFile.RadixPositions, "positions.header.latitude");
    public string LabelRightAscension => _rosetta.GetText(RbFile.RadixPositions, "positions.header.rightascension");
    public string LabelDeclination    => _rosetta.GetText(RbFile.RadixPositions, "positions.header.declination");
    public string LabelDistance       => _rosetta.GetText(RbFile.RadixPositions, "positions.header.distance");
    public string LabelAzimuth        => _rosetta.GetText(RbFile.RadixPositions, "positions.header.azimuth");
    public string LabelAltitude       => _rosetta.GetText(RbFile.RadixPositions, "positions.header.altitude");
    public string LabelCusp           => _rosetta.GetText(RbFile.RadixPositions, "positions.header.cusp");
    public string LabelEmpty          => _rosetta.GetText(RbFile.RadixPositions, "positions.empty");
    public string LabelTitle          => _rosetta.GetText(RbFile.RadixPositions, "positions.title");
    public string LabelExportPdf      => _rosetta.GetText(RbFile.RadixPositions, "positions.export.pdf");
    public string LabelExportError    => _rosetta.GetText(RbFile.RadixPositions, "positions.export.error");
    public string TooltipHelp         => _rosetta.GetText(RbFile.RadixPositions, "positions.help.tooltip");
    public string LabelPorphyryFallback => _rosetta.GetText(RbFile.RadixPositions, "positions.warning.porphyryfallback");

    /// <summary>True when the houses were calculated with Porphyry because the house system fails at this latitude.</summary>
    public bool HasPorphyryFallback { get; private set; }

    /// <summary>The tables with factors and cusps for the PDF export.</summary>
    public IReadOnlyList<PositionsPdfTable> ExportTables =>
    [
        new([
                ("", 30), (LabelLength, 100), (LabelSpeed, 35), (LabelLatitude, 95), (LabelRightAscension, 110),
                (LabelDeclination, 95), (LabelDistance, 90), (LabelAzimuth, 95), (LabelAltitude, 95)
            ],
            PlanetRows.Select(r => (IReadOnlyList<PositionsPdfCell>)
            [
                new("", r.Glyph), new(r.LongitudeDms, r.LongitudeSignGlyph), new(r.Speed), new(r.Latitude),
                new(r.RightAscension), new(r.Declination), new(r.Distance), new(r.Azimuth), new(r.Altitude)
            ]).ToList()),
        new([
                (LabelCusp, 50), (LabelLength, 100), (LabelRightAscension, 110), (LabelDeclination, 95),
                (LabelAzimuth, 95), (LabelAltitude, 95)
            ],
            CuspRows.Select(r => (IReadOnlyList<PositionsPdfCell>)
            [
                new(r.Cusp), new(r.LongitudeDms, r.LongitudeSignGlyph), new(r.RightAscension),
                new(r.Declination), new(r.Azimuth), new(r.Altitude)
            ]).ToList(),
            HasPorphyryFallback ? LabelPorphyryFallback : "")
    ];

    public event PropertyChangedEventHandler? PropertyChanged;

    public void LoadChart(FullChart? chart)
    {
        PlanetRows.Clear();
        CuspRows.Clear();
        HasPorphyryFallback = chart?.HousePositions.PorphyryFallback == true;
        OnPropertyChanged(nameof(HasPorphyryFallback));

        if (chart == null)
        {
            HasData = false;
            return;
        }

        var factorConfig = _configContext?.ActiveConfig.FactorConfig;
        var (planetRows, cuspRows) = _model.BuildRows(chart, factorConfig,
            _rosetta.GetText(RbFile.RadixPositions, "positions.cusp.ascendant"),
            _rosetta.GetText(RbFile.RadixPositions, "positions.cusp.mc"),
            _configContext?.ActiveConfig.CalculationConfig);
        foreach (var row in planetRows)
            PlanetRows.Add(row);

        foreach (var row in cuspRows)
            CuspRows.Add(row);

        HasData = PlanetRows.Count > 0 || CuspRows.Count > 0;
        OnPropertyChanged(nameof(PlanetRows));
        OnPropertyChanged(nameof(CuspRows));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
