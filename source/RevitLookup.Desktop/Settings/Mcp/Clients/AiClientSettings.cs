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
using Microsoft.Extensions.Logging;
using RevitLookup.Desktop.Settings.CommandLine;
using RevitLookup.Desktop.Settings.Mcp.Clients.Formats;

namespace RevitLookup.Desktop.Settings.Mcp.Clients;

/// <summary>
///     Represents the settings files of the AI clients on this computer.
/// </summary>
/// <param name="folders">The folders with the settings of the clients.</param>
/// <param name="launcherFolders">The folders in which the installer puts the launcher.</param>
/// <param name="terminalFolders">The folders in which a client finds the command <c>revitlookup</c>.</param>
/// <param name="logger">The logger of the changes.</param>
internal sealed partial class AiClientSettings(AiClientFolders folders, LauncherFolders launcherFolders, TerminalFolders terminalFolders, ILogger<AiClientSettings> logger)
{
    // The codes of Windows: https://learn.microsoft.com/windows/win32/debug/system-error-codes
    private const int SharingViolation = unchecked((int)0x80070020);
    private const int LockViolation = unchecked((int)0x80070021);
    private const int HandleDiskFull = unchecked((int)0x80070027);
    private const int DiskFull = unchecked((int)0x80070070);

    // A replacement of invalid bytes changes the settings of another server
    private static readonly UTF8Encoding StrictEncoding = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>
    ///     Gets the supported clients.
    /// </summary>
    public IReadOnlyList<AiClient> Clients { get; } = AiClient.CreateAll(folders);

    /// <summary>
    ///     Gets the entry for the settings of each client.
    /// </summary>
    /// <value>The full path of the launcher, or the full path of the program next to the window if no launcher is installed.</value>
    /// <remarks>The launcher starts the server of any installed version.</remarks>
    public ServerEntry Entry => launcherFolders.FindLauncher() is { } launcherPath ? ServerEntry.Installed with { Command = launcherPath } : ServerEntry.Installed;

    /// <summary>
    ///     Reads the state of a client.
    /// </summary>
    /// <param name="client">The client.</param>
    /// <returns>The state.</returns>
    /// <exception cref="AiClientException">The file has an error, or the system refuses the access to it.</exception>
    public AiClientState Read(AiClient client)
    {
        return Run(client, path => client.Format.Read(ReadText(path).Text) switch
        {
            null => AiClientState.NotConfigured,
            { } entry when entry.IsSameServer(Entry) || IsLauncher(entry) => AiClientState.Configured,
            _ => AiClientState.Outdated
        });
    }

    /// <summary>
    ///     Adds the server to the settings of a client.
    /// </summary>
    /// <param name="client">The client.</param>
    /// <exception cref="AiClientException">The file has an error, or the system refuses the access to it.</exception>
    public void Configure(AiClient client)
    {
        Change(client, (format, text) => format.Write(text, Entry));
        LogConfigured(logger, client.Name);
    }

    /// <summary>
    ///     Removes the server from the settings of a client.
    /// </summary>
    /// <param name="client">The client.</param>
    /// <exception cref="AiClientException">The file has an error, or the system refuses the access to it.</exception>
    public void Remove(AiClient client)
    {
        Change(client, static (format, text) => format.Remove(text));
        LogRemoved(logger, client.Name);
    }

    /// <summary>
    ///     Describes why the system refused to read or to change a settings file.
    /// </summary>
    /// <param name="exception">The exception of the system.</param>
    /// <returns>The text for the user.</returns>
    public static string DescribeFailure(Exception exception)
    {
        return exception switch
        {
            UnauthorizedAccessException => "Can't open the settings file: it is read-only, or access is denied",
            IOException { HResult: SharingViolation or LockViolation } => "Can't open the settings file: it is open in another program",
            IOException { HResult: HandleDiskFull or DiskFull } => "Can't save the settings file: the disk is full",
            _ => $"Can't open the settings file: {exception.Message}"
        };
    }

    /// <summary>
    ///     Determines whether an entry starts the server with a launcher, by its name or by the path of an existing file.
    /// </summary>
    private bool IsLauncher(ServerEntry entry)
    {
        if (!TerminalFolders.ProgramName.Equals(Path.GetFileNameWithoutExtension(entry.Command), StringComparison.OrdinalIgnoreCase) || !entry.Arguments.SequenceEqual(ServerEntry.Installed.Arguments))
        {
            return false;
        }

        return Path.IsPathFullyQualified(entry.Command!) ? File.Exists(entry.Command) : terminalFolders.Contains(TerminalFolders.ProgramName);
    }

    private void Change(AiClient client, Func<IClientFormat, string, string> change)
    {
        Run(client, path =>
        {
            var (text, preamble) = ReadText(path);
            var changedText = change(client.Format, text);
            if (changedText != text)
            {
                Write(path, [..preamble, ..StrictEncoding.GetBytes(changedText)]);
            }

            return true;
        });
    }

    private TResult Run<TResult>(AiClient client, Func<string, TResult> action)
    {
        try
        {
            // A move over a symbolic link replaces the link, not its target
            var path = File.Exists(client.SettingsPath) ? File.ResolveLinkTarget(client.SettingsPath, returnFinalTarget: true)?.FullName ?? client.SettingsPath : client.SettingsPath;

            return action(path);
        }
        catch (FormatException exception)
        {
            LogFailed(logger, exception, client.Name);
            throw new AiClientException(exception.Message, exception);
        }
        catch (DecoderFallbackException exception)
        {
            LogFailed(logger, exception, client.Name);
            throw new AiClientException("Can't read the settings file: save it in the encoding UTF-8", exception);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogFailed(logger, exception, client.Name);
            throw new AiClientException(DescribeFailure(exception), exception);
        }
    }

    private static (string Text, byte[] Preamble) ReadText(string path)
    {
        if (!File.Exists(path))
        {
            return ("", []);
        }

        var bytes = File.ReadAllBytes(path);
        var preamble = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble) ? Encoding.UTF8.Preamble : [];

        return (StrictEncoding.GetString(bytes.AsSpan(preamble.Length)), preamble.ToArray());
    }

    private static void Write(string path, byte[] content)
    {
        if (new FileInfo(path) is { Exists: true, IsReadOnly: true })
        {
            throw new UnauthorizedAccessException("The file is read-only.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // The client reads the previous or the changed file, never a part of it. The copy has the permissions of the file.
        var temporaryPath = $"{path}.{Environment.ProcessId}.tmp";
        try
        {
            if (File.Exists(path))
            {
                File.Copy(path, temporaryPath, overwrite: true);
            }

            File.WriteAllBytes(temporaryPath, content);
            Replace(path, temporaryPath, content);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    private static void Replace(string path, string temporaryPath, byte[] content)
    {
        try
        {
            File.Move(temporaryPath, path, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A client that has the file open can block the replacement and accept a write
            File.WriteAllBytes(path, content);
        }
    }

    [LoggerMessage(LogLevel.Information, "The MCP server is in the settings of {Client}")]
    private static partial void LogConfigured(ILogger logger, string client);

    [LoggerMessage(LogLevel.Information, "The MCP server is removed from the settings of {Client}")]
    private static partial void LogRemoved(ILogger logger, string client);

    [LoggerMessage(LogLevel.Warning, "The settings of {Client} could not be read or changed")]
    private static partial void LogFailed(ILogger logger, Exception exception, string client);
}
