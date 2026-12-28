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

namespace RevitLookup.Cli.Commands;

/// <summary>
///     Represents the option that limits the number of the results.
/// </summary>
internal sealed class LimitOption : Option<int>
{
    /// <summary>
    ///     The default limit, as in the <see href="https://cli.github.com/manual/gh_issue_list">GitHub CLI</see>.
    /// </summary>
    public const int DefaultLimit = 30;

    /// <summary>
    ///     Initializes a new instance of the <see cref="LimitOption" /> class.
    /// </summary>
    /// <param name="description">The results that the option limits.</param>
    public LimitOption(string description) : base("--limit")
    {
        HelpName = "count";
        Description = $"{description} (default {DefaultLimit})";
        DefaultValueFactory = static _ => DefaultLimit;

        Validators.Add(static result =>
        {
            if (result.Tokens is [var token] && !(int.TryParse(token.Value, out var limit) && limit > 0))
            {
                result.AddError($"The limit '{token.Value}' is not valid. Set '--limit' to a whole number from 1.");
            }
        });
    }
}
