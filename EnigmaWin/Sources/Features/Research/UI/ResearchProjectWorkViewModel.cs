// ResearchProjectWorkViewModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Research.Analysis;
using EnigmaWin.Sources.Features.Research.Inquiries;
using EnigmaWin.Sources.Features.Research.Pipeline;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using InquiriesEnum = EnigmaWin.Sources.Features.Research.Inquiries.Inquiries;

namespace EnigmaWin.Sources.Features.Research.UI;

public sealed partial class ResearchProjectWorkViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IRosetta           _rosetta;
    private readonly ResearchProject    _project;
    private CancellationTokenSource?    _cts;

    // ── Labels ────────────────────────────────────────────────────────────────

    public string LabelTitle           => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.title");
    public string LabelSectionInfo     => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.section.info");
    public string LabelSectionData     => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.section.data");
    public string LabelName            => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.name");
    public string LabelDescription     => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.description");
    public string LabelInquiry         => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.inquiry");
    public string LabelFactors         => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.factors");
    public string LabelAspects         => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.aspects");
    public string LabelHouseSystem     => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.housesystem");
    public string LabelOrb             => _rosetta.GetText(RbFile.ResearchProjects,
        _isBaseOrb ? "view.researchprojectworkscreen.label.baseorb" : "view.researchprojectworkscreen.label.orb");
    public string LabelDials           => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.dials");
    public string LabelHarmonicNr      => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.harmonicnr");
    public string LabelCgMult          => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.cgmult");
    public string LabelPath            => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.path");
    public string LabelCreated         => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.created");
    public string LabelObserverPosition => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.observerposition");
    public string LabelAyanamsha       => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.ayanamsha");
    public string LabelProjectionType  => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.projectiontype");
    public string LabelLunarNode       => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.lunarnode");
    public string LabelLotsType        => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.lotstype");
    public string LabelFileType        => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.filetype");
    public string LabelDataFile        => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.label.datafile");
    public string LabelSelectFile      => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.button.selectfile");
    public string LabelStart           => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.button.start");
    public string LabelClose           => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.button.close");
    public string LabelStartOrClose    => HasResult ? LabelClose : LabelStart;
    public string LabelCancelRun       => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.button.cancel");
    public string LabelBack            => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.button.back");
    public string TooltipHelp          => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.help.tooltip");

    // ── Project info (read-only display) ─────────────────────────────────────

    public string ProjectName        { get; }
    public string ProjectDescription { get; }
    public string InquiryDisplay     { get; }
    public string FactorsDisplay     { get; }
    public string CgMultDisplay      { get; }
    public string PathDisplay        { get; }
    public string CreatedDisplay     { get; }

    // inquiry-specific info rows
    public bool   ShowAspects        { get; }
    public string AspectsDisplay     { get; } = "";
    public bool   ShowHouseSystem    { get; }
    public string HouseSystemDisplay { get; } = "";
    public bool   ShowOrb            { get; }
    private readonly bool _isBaseOrb;
    public string OrbDisplay         { get; } = "";
    public bool   ShowDials          { get; }
    public string DialsDisplay       { get; } = "";
    public bool   ShowHarmonicNr     { get; }
    public string HarmonicNrDisplay  { get; } = "";

    // Calculation settings (all inquiry types)
    public bool   ShowCalculationConfig    { get; }
    public string ObserverPositionDisplay  { get; } = "";
    public string AyanamshaDisplay         { get; } = "";
    public string ProjectionTypeDisplay    { get; } = "";
    public string LunarNodeDisplay         { get; } = "";
    public string LotsTypeDisplay          { get; } = "";

    // ── File selection ────────────────────────────────────────────────────────

    public IReadOnlyList<DataFileTypeItem> FileTypeItems { get; }

    [ObservableProperty]
    private DataFileTypeItem? selectedFileTypeItem;

    [ObservableProperty]
    private string selectedFilePath = "";

    [ObservableProperty]
    private string fileStatusMessage = "";

    [ObservableProperty]
    private bool fileStatusIsError;

    public bool HasFileStatus   => !string.IsNullOrEmpty(FileStatusMessage);
    public bool HasFileStatusOk => HasFileStatus && !FileStatusIsError;

    public string SelectedFileDisplay =>
        string.IsNullOrEmpty(SelectedFilePath) ? "-" : SelectedFilePath;

    // ── Inline result ─────────────────────────────────────────────────────────

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResult))]
    [NotifyPropertyChangedFor(nameof(LabelStartOrClose))]
    [NotifyPropertyChangedFor(nameof(CanStart))]
    private ResearchResultViewModel? inlineResult;

    public bool HasResult => InlineResult is not null;

    // ── Pipeline progress ─────────────────────────────────────────────────────

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStart))]
    [NotifyPropertyChangedFor(nameof(CanNavigate))]
    private bool isRunning;

    [ObservableProperty]
    private double progressFraction;

    [ObservableProperty]
    private string progressPhaseLabel = "";

    [ObservableProperty]
    private string resultMessage = "";

    [ObservableProperty]
    private bool resultIsError;

    public bool HasResultMessage => !string.IsNullOrEmpty(ResultMessage);
    public bool CanStart         => HasResult || (!string.IsNullOrEmpty(SelectedFilePath) && !IsRunning);
    public bool CanNavigate      => !IsRunning;

    // ── Constructor ──────────────────────────────────────────────────────────

    public ResearchProjectWorkViewModel(
        IRosetta rosetta,
        INavigationService navigationService,
        ResearchProject project)
    {
        _rosetta           = rosetta;
        _navigationService = navigationService;
        _project           = project;

        ProjectName        = project.Name;
        ProjectDescription = string.IsNullOrEmpty(project.Description) ? "-" : project.Description;
        CgMultDisplay      = project.CgMultiplication.ToString();
        PathDisplay        = project.Path;
        CreatedDisplay     = project.CreationDate.ToLocalTime().ToString("yyyy-MM-dd HH:mm");

        InquiryDisplay = rosetta.GetText(RbFile.Localizable, InquiryKey(project.Inquiry));

        ResearchConfig? config = null;
        try { config = ResearchConfig.FromJson(project.Config); } catch { }

        if (config is not null)
        {
            FactorsDisplay = string.Join(", ", config.EnabledFactors
                .Select(f => rosetta.GetText(RbFile.Localizable, f.LocalizedName())));

            switch (project.Inquiry)
            {
                case InquiriesEnum.FactorsInHouses:
                    ShowHouseSystem  = true;
                    HouseSystemDisplay = rosetta.GetText(RbFile.Localizable, config.HouseSystem.LocalizedName());
                    break;

                case InquiriesEnum.Aspects:
                    // All selected aspects, in the order of the Aspects enum.
                    ShowAspects    = true;
                    AspectsDisplay = string.Join(", ", (config.EnabledAspectIds ?? [])
                        .OrderBy(id => id)
                        .Where(id => Enum.IsDefined(typeof(Aspects), id))
                        .Select(id => rosetta.GetText(RbFile.Localizable, ((Aspects)id).LocalizedName())));
                    ShowOrb    = true;
                    _isBaseOrb = true;
                    OrbDisplay = FormatBaseOrb(config.AspectOrbOverride, config.OrbConfig?.AspectBaseOrb, rosetta);
                    break;

                case InquiriesEnum.Unaspect:
                    ShowOrb    = true;
                    _isBaseOrb = true;
                    OrbDisplay = FormatBaseOrb(config.UnaspectOrbOverride, config.OrbConfig?.AspectBaseOrb, rosetta);
                    break;

                case InquiriesEnum.Midpoints:
                    ShowDials  = true;
                    ShowOrb    = true;
                    DialsDisplay = config.EnabledDialSizes is { } dials
                        ? string.Join(", ", dials.Select(d => $"{d}°"))
                        : "";
                    OrbDisplay = FormatMidpointOrbs(config);
                    break;

                case InquiriesEnum.Harmonics:
                    ShowHarmonicNr  = true;
                    ShowOrb         = true;
                    HarmonicNrDisplay = (config.HarmonicNumber ?? 5).ToString();
                    OrbDisplay = FormatOrb(config.HarmonicOrbOverride ?? config.OrbConfig?.HarmonicOrb);
                    break;

                case InquiriesEnum.Parallels:
                    ShowOrb   = true;
                    OrbDisplay = FormatOrb(config.ParallelOrbOverride ?? config.OrbConfig?.ParallelOrb);
                    break;

                case InquiriesEnum.DeclMidpoints:
                    ShowOrb   = true;
                    OrbDisplay = FormatOrb(config.DeclMidpointOrbOverride ?? config.OrbConfig?.DeclinationMidpointOrb);
                    break;
            }

            if (config.CalculationConfig is { } calcConfig)
            {
                ShowCalculationConfig   = true;
                ObserverPositionDisplay = rosetta.GetText(RbFile.Localizable, calcConfig.ObserverPosition.LocalizedName());
                AyanamshaDisplay        = rosetta.GetText(RbFile.Localizable, calcConfig.Ayanamsha.LocalizedName());
                ProjectionTypeDisplay   = rosetta.GetText(RbFile.Localizable, calcConfig.ProjectionType.LocalizedName());
                LunarNodeDisplay        = rosetta.GetText(RbFile.Localizable, calcConfig.LunarNodeType.LocalizedName());
                LotsTypeDisplay         = rosetta.GetText(RbFile.Localizable, calcConfig.LotsType.LocalizedName());
            }
        }
        else
        {
            FactorsDisplay = "";
        }

        FileTypeItems = new List<DataFileTypeItem>
        {
            new(DataFileType.StandardEnigma, rosetta.GetText(RbFile.ResearchProjects, "enum.datafiletype.standardenigma")),
            new(DataFileType.Gauquelin,      rosetta.GetText(RbFile.ResearchProjects, "enum.datafiletype.gauquelin")),
            new(DataFileType.QuickChart,     rosetta.GetText(RbFile.ResearchProjects, "enum.datafiletype.quickchart"))
        };
        SelectedFileTypeItem = FileTypeItems[0];
    }

    // ── Actions ──────────────────────────────────────────────────────────────

    public void Back()  => _navigationService.NavigateMain(AppRoutes.ResearchProjectListAll);

    public void Close() => _navigationService.NavigateMain(AppRoutes.ResearchProjects);

    public void Cancel() => _cts?.Cancel();

    public async Task StartAsync()
    {
        if (!CanStart) return;

        var fileType = SelectedFileTypeItem?.Value ?? DataFileType.StandardEnigma;
        var filePath = SelectedFilePath;

        ResearchConfig config;
        try { config = ResearchConfig.FromJson(_project.Config); }
        catch (Exception ex)
        {
            SetResult(string.Format(_rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.phase.failed"), ImportErrorText.Describe(ex, _rosetta)), isError: true);
            return;
        }

        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        IsRunning       = true;
        ResultMessage   = "";
        ResultIsError   = false;
        ProgressFraction = 0;
        OnPropertyChanged(nameof(HasResultMessage));

        try
        {
            // ── Phase 1: Import ───────────────────────────────────────────────
            ProgressPhaseLabel = _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.phase.reading");

            await Task.Run(() =>
            {
                ct.ThrowIfCancellationRequested();
                var importer = new ImportOrchestrator();
                importer.Run(filePath, fileType, _project.Path, _project.CgMultiplication);
            }, ct);

            // ── Phase 2: Calculate ────────────────────────────────────────────
            ProgressPhaseLabel = _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.phase.calculating");
            ProgressFraction   = 0;

            var progress = new Progress<PipelineProgress>(p =>
            {
                ProgressFraction   = p.Fraction;
                ProgressPhaseLabel = p.Phase switch
                {
                    PipelinePhase.ReadingInput  => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.phase.reading"),
                    PipelinePhase.Calculating   => _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.phase.calculating"),
                    _ => ProgressPhaseLabel
                };
            });

            var orchestrator = new ResearchPipelineOrchestrator();
            await orchestrator.RunAsync(_project.Path, config, progress, ct);

            // ── Phase 3: Analyse ──────────────────────────────────────────────
            ProgressPhaseLabel = _rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.phase.analysing");

            AnalysisResult analysisResult = await Task.Run(() =>
            {
                ct.ThrowIfCancellationRequested();
                return new AnalysisOrchestrator().Run(_project);
            }, ct);

            // Show results inline below project details
            InlineResult = new ResearchResultViewModel(
                _rosetta, _navigationService, analysisResult, _project, _project.CgMultiplication);
        }
        catch (OperationCanceledException)
        {
            SetResult(_rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.phase.cancelled"), isError: false);
        }
        catch (Exception ex)
        {
            SetResult(string.Format(_rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.phase.failed"), ImportErrorText.Describe(ex, _rosetta)), isError: true);
        }
        finally
        {
            IsRunning = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    // ── Notification helpers ──────────────────────────────────────────────────

    partial void OnSelectedFilePathChanged(string value)
    {
        OnPropertyChanged(nameof(CanStart));
        OnPropertyChanged(nameof(SelectedFileDisplay));
    }

    partial void OnFileStatusMessageChanged(string value)
    {
        OnPropertyChanged(nameof(HasFileStatus));
        OnPropertyChanged(nameof(HasFileStatusOk));
    }

    partial void OnResultMessageChanged(string value)
    {
        OnPropertyChanged(nameof(HasResultMessage));
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private void SetResult(string message, bool isError)
    {
        ResultMessage   = message;
        ResultIsError   = isError;
        ProgressPhaseLabel = "";
    }

    private static string InquiryKey(InquiriesEnum inquiry) => inquiry switch
    {
        InquiriesEnum.FactorsInSigns  => "enum.inquiry.factorsinsigns",
        InquiriesEnum.FactorsInHouses => "enum.inquiry.factorsinhouses",
        InquiriesEnum.Aspects         => "enum.inquiry.aspects",
        InquiriesEnum.Unaspect        => "enum.inquiry.unaspect",
        InquiriesEnum.Midpoints       => "enum.inquiry.midpoints",
        InquiriesEnum.Harmonics       => "enum.inquiry.harmonics",
        InquiriesEnum.Parallels       => "enum.inquiry.parallels",
        InquiriesEnum.DeclMidpoints   => "enum.inquiry.declmidpoints",
        InquiriesEnum.Oob             => "enum.inquiry.oob",
        _                             => inquiry.ToString()
    };

    private static string FormatOrb(double? value)
    {
        if (value is null) return "-";
        var deg = (int)value.Value;
        var min = (int)Math.Round((value.Value - deg) * 60.0);
        if (min >= 60) { deg++; min = 0; }
        return $"{deg}° {min}'";
    }

    /// <summary>Formats a base orb; a value taken from the configuration gets the suffix 'according to configuration'.</summary>
    private static string FormatBaseOrb(double? overrideOrb, double? configOrb, IRosetta rosetta)
    {
        if (overrideOrb is not null) return FormatOrb(overrideOrb);
        if (configOrb is null) return "-";
        return $"{FormatOrb(configOrb)} {rosetta.GetText(RbFile.ResearchProjects, "view.researchprojectworkscreen.baseorb.fromconfig")}";
    }

    private static string FormatMidpointOrbs(ResearchConfig config)
    {
        if (config.EnabledDialSizes is null || config.OrbConfig is null) return "-";
        var parts = config.EnabledDialSizes.Select(size => size switch
        {
            360 => $"360°: {FormatOrb(config.OrbConfig.Midpoint360DialOrb)}",
            90  => $"90°: {FormatOrb(config.OrbConfig.Midpoint90DialOrb)}",
            45  => $"45°: {FormatOrb(config.OrbConfig.Midpoint45DialOrb)}",
            _   => ""
        }).Where(s => s.Length > 0);
        return string.Join("  ", parts);
    }
}

public sealed record DataFileTypeItem(DataFileType Value, string DisplayName)
{
    public override string ToString() => DisplayName;
}
