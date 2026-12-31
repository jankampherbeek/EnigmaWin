// ImportErrorText.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using EnigmaWin.Sources.Features.Research.Pipeline;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Research.UI;

/// <summary>Localized text for an error during the import of a data file and the calculations that follow.</summary>
public static class ImportErrorText
{
    private const string Prefix = "view.researchprojectworkscreen.file.";

    public static string Describe(Exception exception, IRosetta rosetta)
    {
        return exception switch
        {
            DataImportException e => e.Failure switch
            {
                DataImportFailure.ParseError => string.Format(Text("errorline"), e.Line, e.Value),
                DataImportFailure.OutOfRange => string.Format(Text("errorrange"), e.Line, FieldName(e.Field), e.Value),
                DataImportFailure.Unreadable => string.Format(Text("errorunreadable"), e.Value),
                _                            => Text("errornodata")
            },
            ImportException e => e.Failure switch
            {
                ImportFailure.Unreadable => string.Format(Text("errorunreadable"), Cause(e)),
                ImportFailure.Database   => string.Format(Text("errordatabase"), Cause(e)),
                _                        => Text("errornodata")
            },
            _ => exception.Message
        };

        string Text(string key) => rosetta.GetText(RbFile.ResearchProjects, Prefix + key);

        // Some formats have the time zone and daylight saving time as separate fields; together they are the offset.
        string FieldName(string field) => Text("field." + (field is "timezone" or "zone+dst" ? "offset" : field));
    }

    private static string Cause(Exception exception) => (exception.InnerException ?? exception).Message;
}
