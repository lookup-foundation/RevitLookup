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

using System.Text.RegularExpressions;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Playground.Revit.RevitApi;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Session;

/// <summary>
///     Creates the commands that an add-in can post to Revit.
/// </summary>
internal static partial class SampleCommands
{
    /// <summary>
    ///     The identifier of the command that posts a command of Revit.
    /// </summary>
    public const string PostActionId = "post";

    private static readonly Dictionary<string, string> Shortcuts = new()
    {
        ["Align"] = "AL",
        ["AlignedDimension"] = "DI",
        ["ArchitecturalWall"] = "WA",
        ["Array"] = "AR",
        ["Beam"] = "BM",
        ["Copy"] = "CO",
        ["CreateGroup"] = "GP",
        ["CreateSimilar"] = "CS",
        ["Delete"] = "DE",
        ["DetailLine"] = "DL",
        ["Door"] = "DR",
        ["Duct"] = "DT",
        ["FindOrReplace"] = "FR",
        ["Grid"] = "GR",
        ["Level"] = "LL",
        ["Linework"] = "LW",
        ["MatchTypeProperties"] = "MA",
        ["MirrorDrawAxis"] = "DM",
        ["MirrorPickAxis"] = "MM",
        ["ModelLine"] = "LI",
        ["Move"] = "MV",
        ["Offset"] = "OF",
        ["Paint"] = "PT",
        ["Pin"] = "PN",
        ["Pipe"] = "PI",
        ["PlaceAComponent"] = "CM",
        ["ProjectUnits"] = "UN",
        ["ReferencePlane"] = "RP",
        ["Room"] = "RM",
        ["RoomTag"] = "RT",
        ["Rotate"] = "RO",
        ["Save"] = "Ctrl+S",
        ["Scale"] = "RE",
        ["SplitElement"] = "SL",
        ["SplitFace"] = "SF",
        ["StructuralColumn"] = "CL",
        ["TagByCategory"] = "TG",
        ["Text"] = "TX",
        ["ThinLines"] = "TL",
        ["TrimOrExtendToCorner"] = "TR",
        ["Undo"] = "Ctrl+Z",
        ["Unpin"] = "UP",
        ["VisibilityOrGraphics"] = "VG",
        ["Window"] = "WN"
    };

    /// <summary>
    ///     Creates the commands of a version of Revit.
    /// </summary>
    /// <param name="catalog">The Revit API of the version.</param>
    /// <returns>The commands in the order of their names.</returns>
    public static IReadOnlyList<SampleObject> Create(ApiCatalog catalog)
    {
        return catalog.GetEnumerationNames("Autodesk.Revit.UI.PostableCommand")!
            .Select(CreateCommand)
            .OrderBy(static command => command.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    /// <summary>
    ///     Inserts a space before each word of a name in the Revit API.
    /// </summary>
    /// <param name="name">The name, for example <c>ArchitecturalWall</c>.</param>
    /// <returns>The words of the name.</returns>
    public static string SeparateWords(string name)
    {
        return WordStart.Replace(name, " ");
    }

    private static SampleObject CreateCommand(string postableCommand)
    {
        var shortcut = Shortcuts.GetValueOrDefault(postableCommand);

        return new SampleObject("Autodesk.Revit.UI.RevitCommandId", SeparateWords(postableCommand))
        {
            Key = $"Commands[\"{postableCommand}\"]",
            Alias = postableCommand,
            Description = shortcut,
            Actions = [new ObjectAction { Id = PostActionId, Name = "Run in Revit", CanExecute = true, ChangesModel = false }],
            Values = memberName => memberName switch
            {
                "CanHaveBinding" => true,
                "HasBinding" => false,
                "GetInternalCommandName" => $"ID_{SeparateWords(postableCommand).Replace(' ', '_').ToUpperInvariant()}",
                "Id" => 32_768 + StableHash.Compute(postableCommand) % 9_000,
                _ => null
            }
        };
    }

    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial Regex WordStart { get; }
}
