// SolarInputViewModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

namespace EnigmaWin.Sources.Features.Progressive.Solar.UI;

public sealed class SolarInputViewModel
{
    public SolarViewModel Inner { get; }

    /// <summary>Created each time the input screen is opened: the input fields get their defaults from the
    /// configuration (same as the Apple version, where this happens when the input screen appears).</summary>
    public SolarInputViewModel(SolarViewModel inner)
    {
        Inner = inner;
        Inner.ApplyConfigDefaults();
    }
}
