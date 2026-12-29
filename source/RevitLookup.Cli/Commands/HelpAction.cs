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

using System.CommandLine;
using System.CommandLine.Invocation;
using System.Text;

namespace RevitLookup.Cli.Commands;

/// <summary>
///     Prints the help of a command in the layout of the GitHub CLI.
/// </summary>
/// <param name="sharedOptions">The options that the help of the program lists for the commands of the model.</param>
internal sealed class HelpAction(IReadOnlyList<Option> sharedOptions) : SynchronousCommandLineAction
{
    /// <summary>
    ///     The name of the program in the texts.
    /// </summary>
    public const string ProgramName = "revitlookup";

    private const int CommandGap = 5;
    private const int OptionGap = 3;

    /// <summary>
    ///     The rule by which the launcher selects the version of Revit.
    /// </summary>
    private static readonly string[] VersionRule =
    [
        "'--session' selects a Revit by its year or its ID.",
        "Without it, a command uses the only open Revit.",
        "If several versions of Revit are open, only 'mcp' starts and uses the latest one.",
        "If Revit is closed, the latest installed version runs the command."
    ];

    /// <summary>
    ///     Returns the names from the program to a command.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <returns>The names, for example <c>revitlookup session list</c>.</returns>
    public static string GetCommandLine(Command command)
    {
        return command.Parents.OfType<Command>().FirstOrDefault() is { } parent ? $"{GetCommandLine(parent)} {command.Name}" : ProgramName;
    }

    /// <inheritdoc />
    public override int Invoke(ParseResult parseResult)
    {
        var command = parseResult.CommandResult.Command;
        var options = command is RootCommand ? sharedOptions : command.Options.Where(static option => option is not System.CommandLine.Help.HelpOption);

        var text = new StringBuilder();
        text.AppendLine(command.Description);
        AppendSection(text, "USAGE", [GetUsage(command)]);
        AppendTable(text, "COMMANDS", command.Subcommands.Where(static subcommand => !subcommand.Hidden).Select(static subcommand => (subcommand.Name, subcommand.Description)), CommandGap);
        AppendTable(text, "ARGUMENTS", command.Arguments.Select(static argument => (argument.Name, argument.Description)), OptionGap);
        AppendTable(text, "FLAGS", options.Select(static option => (GetSyntax(option), option.Description)), OptionGap);
        AppendSection(text, "VERSION OF REVIT", command is RootCommand ? VersionRule : []);
        AppendSection(text, "EXAMPLES", command is DocumentedCommand { Examples: var examples } ? examples : []);
        parseResult.InvocationConfiguration.Output.Write(text);

        return CommandLine.Success;
    }

    private static string GetUsage(Command command)
    {
        if (command is DocumentedCommand { Usage: { } text })
        {
            return $"{GetCommandLine(command)} {text}";
        }

        var usage = new StringBuilder(GetCommandLine(command));

        if (command.Subcommands.Count > 0)
        {
            usage.Append(" <command>");
        }

        foreach (var argument in command.Arguments)
        {
            var name = argument.Arity.MinimumNumberOfValues > 0 ? $"<{argument.Name}>" : $"[{argument.Name}]";
            usage.Append(argument.Arity.MaximumNumberOfValues > 1 ? $" {name}..." : $" {name}");
        }

        return usage.Append(" [flags]").ToString();
    }

    private static string GetSyntax(Option option)
    {
        var alias = option.Aliases.FirstOrDefault() is { } shortName ? $"{shortName}, " : "    ";

        return option.HelpName is { } value ? $"{alias}{option.Name} <{value}>" : $"{alias}{option.Name}";
    }

    private static void AppendTable(StringBuilder text, string title, IEnumerable<(string Name, string? Description)> rows, int gap)
    {
        var items = rows.ToArray();
        var width = items.Select(static item => item.Name.Length).DefaultIfEmpty().Max() + gap;

        AppendSection(text, title, items.Select(item => $"{item.Name.PadRight(width)}{item.Description}"));
    }

    private static void AppendSection(StringBuilder text, string title, IEnumerable<string> lines)
    {
        var isEmpty = true;

        foreach (var line in lines)
        {
            if (isEmpty)
            {
                text.AppendLine().AppendLine(title);
                isEmpty = false;
            }

            text.Append("  ").AppendLine(line);
        }
    }
}
