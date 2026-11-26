// ManualViewModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.IO;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Manual.UI;

/// <summary>
/// The user manual: HTML pages in Resources/Manual/&lt;language&gt;/, with index.html as start page.
/// The same pages are used in the help book of the Apple version.
/// </summary>
public sealed class ManualViewModel
{
    /// <summary>Virtual host under which the manual folder is served to WebView2, so relative links,
    /// style sheets and images work as on a web site.</summary>
    public const string HostName = "manual.enigma";

    private const string FallbackLanguage = "en";

    public string Title      { get; }
    public string LabelClose { get; }
    public string NotFound   { get; }

    /// <summary>Folder with the manual, one subfolder per language.</summary>
    public string ManualFolder { get; } = Path.Combine(AppContext.BaseDirectory, "Resources", "Manual");

    /// <summary>Start page in the language of the user interface, or English when that is not available;
    /// null when the manual is missing.</summary>
    public Uri? StartPage { get; }

    public ManualViewModel(IRosetta rosetta)
    {
        Title      = rosetta.GetText(RbFile.Manual, ManualKeys.Title);
        LabelClose = rosetta.GetText(RbFile.Manual, ManualKeys.Close);
        NotFound   = rosetta.GetText(RbFile.Manual, ManualKeys.NotFound);

        foreach (var language in new[] { rosetta.GetLanguage(), FallbackLanguage })
        {
            if (!File.Exists(Path.Combine(ManualFolder, language, "index.html"))) continue;
            StartPage = new Uri($"https://{HostName}/{language}/index.html");
            break;
        }
    }

    /// <summary>True for an address inside the manual; other addresses are opened in the default browser.</summary>
    public static bool IsManualPage(Uri uri) =>
        string.Equals(uri.Host, HostName, StringComparison.OrdinalIgnoreCase);
}
