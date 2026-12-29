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

using Autodesk.Revit.UI;
using RevitLookup.Inspection.EntryPoints;

namespace RevitLookup.Playground.Revit.Model.Session;

/// <summary>
///     Names the commands that an add-in can post to Revit.
/// </summary>
internal static class SampleCommands
{
    private static readonly Dictionary<string, string> Shortcuts = new Dictionary<PostableCommand, string>
    {
        [PostableCommand.Align] = "AL",
        [PostableCommand.AlignedDimension] = "DI",
        [PostableCommand.ArchitecturalWall] = "WA",
        [PostableCommand.Array] = "AR",
        [PostableCommand.Beam] = "BM",
        [PostableCommand.Copy] = "CO",
        [PostableCommand.CreateGroup] = "GP",
        [PostableCommand.CreateSimilar] = "CS",
        [PostableCommand.Delete] = "DE",
        [PostableCommand.DetailLine] = "DL",
        [PostableCommand.Door] = "DR",
        [PostableCommand.Duct] = "DT",
        [PostableCommand.FindOrReplace] = "FR",
        [PostableCommand.Grid] = "GR",
        [PostableCommand.Level] = "LL",
        [PostableCommand.Linework] = "LW",
        [PostableCommand.MatchTypeProperties] = "MA",
        [PostableCommand.MirrorDrawAxis] = "DM",
        [PostableCommand.MirrorPickAxis] = "MM",
        [PostableCommand.ModelLine] = "LI",
        [PostableCommand.Move] = "MV",
        [PostableCommand.Offset] = "OF",
        [PostableCommand.Paint] = "PT",
        [PostableCommand.Pin] = "PN",
        [PostableCommand.Pipe] = "PI",
        [PostableCommand.PlaceAComponent] = "CM",
        [PostableCommand.ProjectUnits] = "UN",
        [PostableCommand.ReferencePlane] = "RP",
        [PostableCommand.Room] = "RM",
        [PostableCommand.RoomTag] = "RT",
        [PostableCommand.Rotate] = "RO",
        [PostableCommand.Save] = "Ctrl+S",
        [PostableCommand.Scale] = "RE",
        [PostableCommand.SplitElement] = "SL",
        [PostableCommand.SplitFace] = "SF",
        [PostableCommand.StructuralColumn] = "CL",
        [PostableCommand.TagByCategory] = "TG",
        [PostableCommand.Text] = "TX",
        [PostableCommand.ThinLines] = "TL",
        [PostableCommand.TrimOrExtendToCorner] = "TR",
        [PostableCommand.Undo] = "Ctrl+Z",
        [PostableCommand.Unpin] = "UP",
        [PostableCommand.VisibilityOrGraphics] = "VG",
        [PostableCommand.Window] = "WN"
    }.ToDictionary(static shortcut => GetIdentifier(shortcut.Key), static shortcut => shortcut.Value);

    /// <summary>
    ///     Returns the identifier of a command.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <returns>The identifier, which starts with <c>ID_</c>.</returns>
    public static string GetIdentifier(PostableCommand command)
    {
        return $"ID_{PostableCommands.SeparateWords($"{command}").Replace(' ', '_').ToUpperInvariant()}";
    }

    /// <summary>
    ///     Finds the keys that start a command.
    /// </summary>
    /// <param name="identifier">The identifier of the command.</param>
    /// <returns>The keys, or <see langword="null" /> if the command has none.</returns>
    public static string? FindShortcut(string identifier)
    {
        return Shortcuts.GetValueOrDefault(identifier);
    }
}
