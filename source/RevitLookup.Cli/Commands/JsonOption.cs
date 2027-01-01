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
using System.CommandLine.Parsing;
using RevitLookup.Cli.Inspection;

namespace RevitLookup.Cli.Commands;

/// <summary>
///     Represents the option that selects the fields and prints JSON.
/// </summary>
internal sealed class JsonOption : Option<string?>
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="JsonOption" /> class.
    /// </summary>
    public JsonOption() : base("--json")
    {
        HelpName = "fields";
        Description = "Print these fields as JSON. Without a value, print the available fields";
        Arity = ArgumentArity.ZeroOrOne;
    }

    /// <summary>
    ///     Reads the fields from the result of the option.
    /// </summary>
    /// <param name="result">The result of the option.</param>
    /// <returns>The fields, or an empty list if the option has no value.</returns>
    public static IReadOnlyList<string> GetFields(OptionResult result)
    {
        return result.Tokens is [var token, ..] ? PathText.SplitList(token.Value) : [];
    }

    /// <summary>
    ///     Reads the fields from a command line.
    /// </summary>
    /// <param name="parseResult">The parsed command line.</param>
    /// <returns>The fields, an empty list if the option has no value, or <see langword="null" /> if the command line has no option.</returns>
    public IReadOnlyList<string>? GetFields(ParseResult parseResult)
    {
        return parseResult.GetResult(this) is { } result ? GetFields(result) : null;
    }
}
