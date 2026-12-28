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

using System.Text;
using Autodesk.Revit.UI;

namespace RevitLookup.Inspection.EntryPoints;

/// <summary>
///     Provides the commands of Revit that an add-in can start.
/// </summary>
/// <remarks>Only the Revit thread calls the members.</remarks>
internal static class PostableCommands
{
    private static readonly Dictionary<uint, (RevitCommandId CommandId, string Name)> Commands = ReadCommands();

    /// <summary>
    ///     Gets the commands in the order of their names.
    /// </summary>
    public static IReadOnlyList<RevitCommandId> CommandIds { get; } = [..Commands.Values.OrderBy(static command => command.Name, StringComparer.Ordinal).Select(static command => command.CommandId)];

    /// <summary>
    ///     Returns the name of a command in <see cref="PostableCommand" />.
    /// </summary>
    /// <param name="commandId">The command.</param>
    /// <returns>The name, or <see langword="null" /> if <see cref="PostableCommand" /> doesn't contain the command.</returns>
    public static string? FindName(RevitCommandId commandId)
    {
        return Commands.TryGetValue(commandId.Id, out var command) ? command.Name : null;
    }

    /// <summary>
    ///     Separates the words of a name.
    /// </summary>
    /// <param name="name">The name in <see cref="PostableCommand" />, for example <c>ArchitecturalWall</c>.</param>
    /// <returns>The words, for example <c>Architectural Wall</c>.</returns>
    public static string SeparateWords(string name)
    {
        var words = new StringBuilder(name.Length);

        for (var i = 0; i < name.Length; i++)
        {
            var isAfterWord = i > 0 && !char.IsUpper(name[i - 1]);
            var isBeforeWord = i > 0 && i + 1 < name.Length && char.IsLower(name[i + 1]);

            if (char.IsUpper(name[i]) && (isAfterWord || isBeforeWord))
            {
                words.Append(' ');
            }

            words.Append(name[i]);
        }

        return words.ToString();
    }

    private static Dictionary<uint, (RevitCommandId CommandId, string Name)> ReadCommands()
    {
        var commands = new Dictionary<uint, (RevitCommandId CommandId, string Name)>();

        foreach (var command in Enum.GetValues<PostableCommand>())
        {
            if (RevitCommandId.LookupPostableCommandId(command) is { } commandId)
            {
                commands[commandId.Id] = (commandId, command.ToString());
            }
        }

        return commands;
    }
}
