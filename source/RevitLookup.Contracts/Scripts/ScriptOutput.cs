// Copyright (c) Lookup Foundation and Contributors
// 
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
// 
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using System.Text.Json.Serialization;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Serialization;

namespace RevitLookup.Contracts.Scripts;

/// <summary>
///     Represents a part of the output of a script.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind", TypeClassifier = typeof(UnknownKindClassifier<ScriptOutput, UnknownOutput>))]
[JsonDerivedType(typeof(TextOutput), "text")]
[JsonDerivedType(typeof(ErrorOutput), "error")]
[JsonDerivedType(typeof(ObjectOutput), "object")]
[JsonDerivedType(typeof(FailureOutput), "failure")]
[JsonDerivedType(typeof(ExitOutput), "exit")]
[JsonDerivedType(typeof(UnknownOutput), "unknown")]
public closed record ScriptOutput;

/// <summary>
///     Represents the text that the script wrote to the standard output.
/// </summary>
public sealed record TextOutput : ScriptOutput
{
    /// <summary>
    ///     Gets or initializes the text with its line breaks.
    /// </summary>
    public required string Text { get; init; }
}

/// <summary>
///     Represents the text that the script wrote to the standard error.
/// </summary>
public sealed record ErrorOutput : ScriptOutput
{
    /// <summary>
    ///     Gets or initializes the text with its line breaks.
    /// </summary>
    public required string Text { get; init; }
}

/// <summary>
///     Represents an object that the script printed with <c>Dump</c>.
/// </summary>
public sealed record ObjectOutput : ScriptOutput
{
    /// <summary>
    ///     Gets or initializes the object as a value.
    /// </summary>
    public required InspectedValue Value { get; init; }

    /// <summary>
    ///     Gets or initializes the paths of the members that the script selected.
    /// </summary>
    /// <value>Defaults to <see langword="null" />, which selects the first members of an object.</value>
    public IReadOnlyList<string>? MemberPaths { get; init; }

    /// <summary>
    ///     Gets or initializes the objects with their members.
    /// </summary>
    /// <value>The object itself, the first items of a collection, or an empty list for a value without members.</value>
    public required IReadOnlyList<DumpedObject> Objects { get; init; }
}

/// <summary>
///     Represents a message of Revit about a transaction of the script.
/// </summary>
public sealed record FailureOutput : ScriptOutput
{
    /// <summary>
    ///     Gets or initializes the message.
    /// </summary>
    public required string Text { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether Revit rolled back the transaction because of the failure.
    /// </summary>
    public required bool IsRolledBack { get; init; }
}

/// <summary>
///     Represents the end of a script.
/// </summary>
public sealed record ExitOutput : ScriptOutput
{
    /// <summary>
    ///     Gets or initializes the exit code of the script.
    /// </summary>
    /// <value>The exit code of a script that failed with an exception is 1.</value>
    public required int ExitCode { get; init; }

    /// <summary>
    ///     Gets or initializes the exception that ended the script, or <see langword="null" /> if the script returned.
    /// </summary>
    public ScriptException? Exception { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether Revit undid the changes of the script.
    /// </summary>
    /// <value>If the script didn't change a model, the value is <see langword="false" />.</value>
    public required bool HasUndoneChanges { get; init; }
}

/// <summary>
///     Represents an output of a kind that this version of RevitLookup doesn't know.
/// </summary>
public sealed record UnknownOutput : ScriptOutput;

/// <summary>
///     Represents an object that <see cref="ObjectOutput" /> contains.
/// </summary>
public sealed record DumpedObject
{
    /// <summary>
    ///     Gets or initializes the path that opens the object, or <see langword="null" /> if only the script has the object.
    /// </summary>
    public string? Path { get; init; }

    /// <summary>
    ///     Gets or initializes the members with their values.
    /// </summary>
    /// <value>The members that the script selected in the order of their paths, or the first members of the object.</value>
    public required IReadOnlyList<InspectedMember> Members { get; init; }

    /// <summary>
    ///     Gets or initializes the number of the members before the limit.
    /// </summary>
    public required int MemberCount { get; init; }
}

/// <summary>
///     Represents an exception of a script.
/// </summary>
public sealed record ScriptException
{
    /// <summary>
    ///     Gets or initializes the full name of the type.
    /// </summary>
    public required string Type { get; init; }

    /// <summary>
    ///     Gets or initializes the message.
    /// </summary>
    public required string Message { get; init; }

    /// <summary>
    ///     Gets or initializes the path of the source file that called the failed code, or <see langword="null" /> if the stack contains no line of the script.
    /// </summary>
    public string? FilePath { get; init; }

    /// <summary>
    ///     Gets or initializes the number of the line in the source file.
    /// </summary>
    public int? LineNumber { get; init; }
}
