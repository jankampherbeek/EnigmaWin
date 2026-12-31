// StoredDateText.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Linq;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Shared.Conversion;

/// <summary>Shows the stored original input of a date, such as "1953 CE 01-29 08:37:30 (UT+01:00) Greg.", in the
/// language of the user. The stored text itself has a fixed format, because it is read back for editing and for
/// export.</summary>
public static class StoredDateText
{
    public static string Localized(string originalInput, IRosetta rosetta)
    {
        return string.Join(" ", originalInput.Split(' ').Select(LocalizedToken));

        string LocalizedToken(string token) => token switch
        {
            "CE"          => Text("enum.yearcount.ce"),
            "BC" or "BCE" => Text("enum.yearcount.bce"),
            "DST"         => Text("enum.dstoption.dst"),
            "DST)"        => Text("enum.dstoption.dst") + ")",
            "Greg."       => Text("shared.calendar.gregorian.short"),
            "Jul."        => Text("shared.calendar.julian.short"),
            _             => token
        };

        string Text(string key) => rosetta.GetText(RbFile.Localizable, key);
    }
}
