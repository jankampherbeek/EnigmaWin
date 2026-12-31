// RadixWorkspaceRouteViewModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.ViewModels.Routes;

public sealed class RadixWorkspaceRouteViewModel
{
    public string Title       { get; }
    public string Description { get; }

    public RadixWorkspaceRouteViewModel(IRosetta rosetta)
    {
        Title       = rosetta.GetText(RbFile.Localizable, "radix.workspace.title");
        Description = rosetta.GetText(RbFile.Localizable, "radix.workspace.description");
    }
}
