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
using System.CommandLine.Help;
using System.CommandLine.Parsing;
using RevitLookup.Cli.Model;
using RevitLookup.Cli.Output;
using RevitLookup.Cli.Sessions;

namespace RevitLookup.Cli.Commands;

/// <summary>
///     Runs the commands of the program.
/// </summary>
internal static class CommandLine
{
    /// <summary>
    ///     The exit code of a command that succeeded.
    /// </summary>
    public const int Success = 0;

    /// <summary>
    ///     The exit code of a command that failed.
    /// </summary>
    public const int Failure = 1;

    /// <summary>
    ///     The exit code of a wrong command line.
    /// </summary>
    public const int WrongCommand = 2;

    private static readonly CommandSyntax Syntax = new()
    {
        Find = $"'{HelpAction.ProgramName} find'",
        Get = $"'{HelpAction.ProgramName} get <id>'",
        Session = "'--session <id>'",
        Limit = "'--limit'",
        Fields = "'--json'",
        FieldsHint = "Run the command with '--json' and no value",
        Commit = "'--commit'",
        HasAlignedColumns = true
    };

    /// <summary>
    ///     Runs a command.
    /// </summary>
    /// <param name="args">The arguments of the program.</param>
    /// <param name="connector">The connector to the open Revit processes.</param>
    /// <param name="output">The writer of the data.</param>
    /// <param name="error">The writer of the messages.</param>
    /// <param name="progress">The writer of the progress of a long operation.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous command.
    ///     The task result is the exit code of the program.
    /// </returns>
    public static async Task<int> RunAsync(string[] args, RevitConnector connector, TextWriter output, TextWriter error, TextWriter progress, CancellationToken cancellationToken)
    {
        // A value can begin with the character @, which starts the name of a response file by default
        var parseResult = CreateRootCommand(connector, progress).Parse(args, new ParserConfiguration { ResponseFileTokenReplacer = null });

        if (parseResult.Action is not HelpAction && GetErrors(parseResult) is { Length: > 0 } parseErrors)
        {
            foreach (var parseError in parseErrors)
            {
                await error.WriteLineAsync(parseError);
            }

            await error.WriteLineAsync($"Run '{HelpAction.GetCommandLine(parseResult.CommandResult.Command)} --help' to see the syntax.");

            return WrongCommand;
        }

        try
        {
            return await parseResult.InvokeAsync(new InvocationConfiguration { Output = output, Error = error, EnableDefaultExceptionHandler = false }, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return Failure;
        }
        catch (Exception exception)
        {
            await error.WriteLineAsync(ErrorMessage.Create(exception, Syntax));

            return Failure;
        }
    }

    /// <summary>
    ///     Writes the result of a command.
    /// </summary>
    /// <param name="configuration">The writers of the command.</param>
    /// <param name="response">The result.</param>
    /// <returns>
    ///     A task that represents the asynchronous write operation.
    ///     The task result is the exit code of a command that succeeded.
    /// </returns>
    public static async Task<int> WriteAsync(InvocationConfiguration configuration, ModelResponse response)
    {
        await configuration.Output.WriteAsync(response.Text);

        foreach (var message in response.Messages)
        {
            await configuration.Error.WriteLineAsync(message);
        }

        return Success;
    }

    /// <summary>
    ///     Creates the program with its commands.
    /// </summary>
    /// <param name="connector">The connection to the open Revit sessions.</param>
    /// <param name="progress">The writer of the progress of a long operation.</param>
    /// <returns>The root command.</returns>
    public static RootCommand CreateRootCommand(RevitConnector connector, TextWriter progress)
    {
        var model = new ModelOperations(connector, Syntax);
        var help = new HelpAction([ModelOptions.CreateSessionOption(), ModelOptions.CreateDocumentOption()]);
        var session = new Command("session", "List the open Revit sessions") { new SessionListCommand(model) };
        session.Action = help;

        var root = new RootCommand("Read and change the model that is open in Revit")
        {
            new FindCommand(model),
            new GetCommand(model),
            new SetCommand(model),
            new RunCommand(model, progress),
            session,
            new McpCommand(connector),
            new BackgroundCommand()
        };

        root.Action = help;
        root.Options.Clear();
        root.Add(new HelpOption { Action = help });

        return root;
    }

    private static string[] GetErrors(ParseResult parseResult)
    {
        // The parser assigns an unknown flag to an argument of the command
        var tokens = parseResult.Tokens.TakeWhile(static token => token.Type is not TokenType.DoubleDash).ToArray();
        var unknownFlags = parseResult.CommandResult.Children
            .OfType<ArgumentResult>()
            .SelectMany(static argument => argument.Tokens)
            .Where(token => token.Value is ['-', not (>= '0' and <= '9'), ..] && tokens.Contains(token))
            .Select(static token => $"The flag '{token.Value}' is unknown. Write '--' before a text that begins with a minus.")
            .ToArray();

        return unknownFlags.Length > 0 ? unknownFlags : parseResult.Errors.Select(static parseError => parseError.Message).ToArray();
    }
}
