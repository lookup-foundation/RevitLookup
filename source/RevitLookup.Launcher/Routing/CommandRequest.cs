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

using RevitLookup.Launcher.Sessions;

namespace RevitLookup.Launcher.Routing;

/// <summary>
///     Represents the part of a command line that selects the version of Revit.
/// </summary>
/// <param name="Kind">The way to select the version.</param>
/// <param name="Session">The value of the option <c>--session</c>, or <see langword="null" /> if the command line has no such option.</param>
/// <param name="Fields">The fields of the list of sessions, or <see langword="null" /> for a table.</param>
/// <remarks>The launcher reports no errors in a command line. The program that receives it reports them.</remarks>
internal sealed record CommandRequest(CommandKind Kind, string? Session = null, IReadOnlyList<string>? Fields = null)
{
    private const string JsonOption = "--json";

    private static readonly string[] SessionOptions = ["--session", "-s"];
    private static readonly string[] HelpOptions = ["--help", "-h", "-?", "/h", "/?"];

    /// <summary>
    ///     Reads a command line.
    /// </summary>
    /// <param name="arguments">The arguments of the launcher.</param>
    /// <returns>The request.</returns>
    public static CommandRequest Read(IReadOnlyList<string> arguments)
    {
        // The arguments after the separator belong to a script
        string[] options = [..arguments.TakeWhile(static argument => argument != "--")];

        if (options.Any(HelpOptions.Contains))
        {
            return new CommandRequest(CommandKind.Other);
        }

        return options switch
        {
            ["find" or "get" or "set" or "run", ..] => new CommandRequest(CommandKind.Model, Session: FindSession(options)),
            ["mcp"] => new CommandRequest(CommandKind.Server),
            ["session", "list"] => new CommandRequest(CommandKind.SessionList),
            ["session", "list", JsonOption, var fields] => ReadSessionList(fields),
            ["session", "list", var option] when GetValue(option, JsonOption) is { } fields => ReadSessionList(fields),
            _ => new CommandRequest(CommandKind.Other)
        };
    }

    private static CommandRequest ReadSessionList(string text)
    {
        var fields = text.Split(',', StringSplitOptions.TrimEntries);

        return fields.All(OpenSession.FieldNames.Contains) ? new CommandRequest(CommandKind.SessionList, Fields: fields) : new CommandRequest(CommandKind.Other);
    }

    private static string? FindSession(string[] options)
    {
        for (var index = 0; index < options.Length; index++)
        {
            if (SessionOptions.Contains(options[index]))
            {
                return options.ElementAtOrDefault(index + 1);
            }

            if (SessionOptions.Select(name => GetValue(options[index], name)).FirstOrDefault(static value => value is not null) is { } value)
            {
                return value;
            }
        }

        return null;
    }

    /// <summary>
    ///     Returns the value that one argument contains together with the name of its option.
    /// </summary>
    /// <returns>The value in <c>--session=2027</c>, <c>--session:2027</c>, or <c>-s2027</c>, or <see langword="null" /> for another argument.</returns>
    private static string? GetValue(string argument, string option)
    {
        if (argument.Length <= option.Length || !argument.StartsWith(option, StringComparison.Ordinal))
        {
            return null;
        }

        if (argument[option.Length] is '=' or ':')
        {
            return argument[(option.Length + 1)..];
        }

        return option.StartsWith("--", StringComparison.Ordinal) ? null : argument[option.Length..];
    }
}
