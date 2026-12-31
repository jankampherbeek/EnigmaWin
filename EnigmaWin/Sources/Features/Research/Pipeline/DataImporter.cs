// DataImporter.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;

namespace EnigmaWin.Sources.Features.Research.Pipeline;

// ── Errors ────────────────────────────────────────────────────────────────────

public enum DataImportFailure { ParseError, OutOfRange, Unreadable, NoData }

/// <summary>The message is meant for the log; ImportErrorText gives the text for the user.</summary>
public sealed class DataImportException : Exception
{
    public DataImportFailure Failure { get; }
    public int    Line  { get; }
    public string Field { get; }
    public string Value { get; }

    private DataImportException(DataImportFailure failure, int line, string field, string value)
        : base($"{failure} at line {line}, field '{field}': '{value}'")
    {
        Failure = failure;
        Line    = line;
        Field   = field;
        Value   = value;
    }

    public static DataImportException ParseError(int line, string text) =>
        new(DataImportFailure.ParseError, line, "", text);

    public static DataImportException OutOfRange(int line, string field, string value) =>
        new(DataImportFailure.OutOfRange, line, field, value);

    public static DataImportException Unreadable(string source) =>
        new(DataImportFailure.Unreadable, 0, "", source);

    public static DataImportException NoData() =>
        new(DataImportFailure.NoData, 0, "", "");
}

// ── Interface ─────────────────────────────────────────────────────────────────

/// <summary>Converts an external data source into a list of ResearchInputRecord.
/// isData is set by the caller — the same interface is used for real data and control-group imports.</summary>
public interface IDataImporter
{
    /// <summary>Parses the source file at the given path and returns validated records.
    /// startId is assigned to the first record; subsequent records increment by 1.</summary>
    List<ResearchInputRecord> Parse(string sourcePath, bool isData, int startId);

    /// <summary>Parses an in-memory string — useful for tests.</summary>
    List<ResearchInputRecord> ParseString(string content, bool isData, int startId);
}
