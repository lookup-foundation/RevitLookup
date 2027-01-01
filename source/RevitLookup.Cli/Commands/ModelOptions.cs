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
using RevitLookup.Cli.Sessions;

namespace RevitLookup.Cli.Commands;

/// <summary>
///     Represents the options that select the Revit and the document of a command.
/// </summary>
internal sealed class ModelOptions
{
    private readonly Option<string?> _document = CreateDocumentOption();
    private readonly Option<string?> _session = CreateSessionOption();

    /// <summary>
    ///     Creates the option for the session.
    /// </summary>
    /// <returns>The option.</returns>
    public static Option<string?> CreateSessionOption()
    {
        return new Option<string?>("--session", "-s") { HelpName = "id", Description = "Use this Revit session, for example 2027" };
    }

    /// <summary>
    ///     Creates the option for the document.
    /// </summary>
    /// <returns>The option.</returns>
    public static Option<string?> CreateDocumentOption()
    {
        return new Option<string?>("--document", "-d") { HelpName = "title", Description = "Use this open document instead of the active one" };
    }

    /// <summary>
    ///     Adds the options to a command.
    /// </summary>
    /// <param name="command">The command.</param>
    public void AddTo(Command command)
    {
        command.Add(_session);
        command.Add(_document);
    }

    /// <summary>
    ///     Reads the options from a command line.
    /// </summary>
    /// <param name="parseResult">The parsed command line.</param>
    /// <returns>The Revit and the document.</returns>
    public ModelSelection GetValue(ParseResult parseResult)
    {
        return new ModelSelection { Session = parseResult.GetValue(_session), Document = parseResult.GetValue(_document) };
    }
}
