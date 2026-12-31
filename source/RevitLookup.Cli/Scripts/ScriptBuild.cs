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

using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using RevitLookup.Cli.Commands;
using RevitLookup.Contracts.Scripts;

namespace RevitLookup.Cli.Scripts;

/// <summary>
///     Represents the temporary folder with a compiled script.
/// </summary>
internal sealed partial class ScriptBuild : IDisposable
{
    /// <summary>
    ///     The first version of the .NET SDK that <see href="https://learn.microsoft.com/dotnet/core/sdk/file-based-apps">compiles a single file</see>.
    /// </summary>
    private const int MinSdkVersion = 10;

    private readonly DirectoryInfo _folder;

    private ScriptBuild(DirectoryInfo folder, string assemblyPath)
    {
        _folder = folder;
        AssemblyPath = assemblyPath;
    }

    /// <summary>
    ///     Gets the path of the compiled assembly.
    /// </summary>
    public string AssemblyPath { get; }

    /// <summary>
    ///     Compiles a script with the installed .NET SDK.
    /// </summary>
    /// <param name="script">The file with the C# code.</param>
    /// <param name="references">The framework and the assemblies of the Revit.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to end the compilation.</param>
    /// <returns>
    ///     A task that represents the asynchronous compilation.
    ///     The task result contains the folder that the caller deletes after the run.
    /// </returns>
    /// <exception cref="CommandException">The computer has no .NET SDK, or the script has errors.</exception>
    /// <remarks>Each compilation has a separate folder, therefore a compilation doesn't replace the assembly of a running script.</remarks>
    public static async Task<ScriptBuild> CreateAsync(FileInfo script, GetReferencesResult references, CancellationToken cancellationToken)
    {
        var folder = Directory.CreateTempSubdirectory("RevitLookup-");

        try
        {
            return new ScriptBuild(folder, await CompileAsync(script, references, folder.FullName, cancellationToken));
        }
        catch
        {
            Delete(folder);
            throw;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Delete(_folder);
    }

    private static async Task<string> CompileAsync(FileInfo script, GetReferencesResult references, string folder, CancellationToken cancellationToken)
    {
        var dumpPath = Path.Combine(folder, "Dump.cs");
        var targetsPath = Path.Combine(folder, "Script.targets");
        var outputPath = Path.Combine(folder, "bin");

        await File.WriteAllTextAsync(dumpPath, references.DumpSource, cancellationToken);
        await File.WriteAllTextAsync(targetsPath, ScriptTargets.Create(references, dumpPath), cancellationToken);

        string[] arguments = ["build", script.FullName, "--output", outputPath, "--nologo", "-v:quiet", $"-p:BeforeTargetFrameworkInferenceTargets={targetsPath}", $"-p:ArtifactsPath={Path.Combine(folder, "obj")}"];
        var (isSuccessful, output) = await ScriptBuildLock.RunAsync(script.FullName, () => RunDotNetAsync(script.DirectoryName!, cancellationToken, arguments), cancellationToken);

        if (!isSuccessful)
        {
            await EnsureSdkAsync(script.DirectoryName!, cancellationToken);
            throw new CommandException(GetErrors(output));
        }

        // A script can change the name of its assembly with '#:property AssemblyName'
        var configurationPath = Directory.EnumerateFiles(outputPath, "*.runtimeconfig.json").Single();

        return configurationPath.Replace(".runtimeconfig.json", ".dll");
    }

    private static void Delete(DirectoryInfo folder)
    {
        try
        {
            folder.Delete(recursive: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Revit locks the native libraries of a script until the runtime unloads the script
        }
    }

    private static async Task EnsureSdkAsync(string folder, CancellationToken cancellationToken)
    {
        var (isSuccessful, version) = await RunDotNetAsync(folder, cancellationToken, "--version");

        if (!isSuccessful)
        {
            throw CreateSdkException($"{Environment.NewLine}{version.Trim()}");
        }

        if (int.Parse(version[..version.IndexOf('.')]) < MinSdkVersion)
        {
            throw CreateSdkException($" The folder of the script uses the version {version.Trim()}.");
        }
    }

    /// <summary>
    ///     Runs a command of the .NET SDK.
    /// </summary>
    /// <remarks>
    ///     <para>The command prints in the encoding of the console that it shares with this program. A Windows console has UTF-8 because the program selects it at the start.</para>
    ///     <para>The output is a file because a pipe remains open until the last process that inherited it ends. On Windows, the SDK starts <see href="https://github.com/dotnet/sdk/blob/v11.0.101/src/Cli/dotnet/Commands/Clean/FileBasedAppArtifacts/CleanFileBasedAppArtifactsCommand.cs">a cleanup in the background</see>, which inherits the output.</para>
    /// </remarks>
    private static async Task<(bool IsSuccessful, string Output)> RunDotNetAsync(string folder, CancellationToken cancellationToken, params IReadOnlyList<string> arguments)
    {
        using var input = File.OpenNullHandle();
        using var output = File.OpenHandle(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()), FileMode.CreateNew, FileAccess.ReadWrite, options: FileOptions.DeleteOnClose);

        var startInfo = new ProcessStartInfo("dotnet", arguments)
        {
            WorkingDirectory = folder,
            StandardInputHandle = input,
            StandardOutputHandle = output,
            StandardErrorHandle = output,
            Environment =
            {
                ["DOTNET_CLI_UI_LANGUAGE"] = "en",
                ["DOTNET_NOLOGO"] = "true",
                ["DOTNET_GENERATE_ASPNET_CERTIFICATE"] = "false",
                ["MSBUILDTERMINALLOGGER"] = "off"
            }
        };

        try
        {
            var status = await Process.RunAsync(startInfo, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            await using var stream = new FileStream(output, FileAccess.Read);
            stream.Position = 0;
            using var reader = new StreamReader(stream, Encoding.UTF8);

            return (status.ExitCode == 0, await reader.ReadToEndAsync(cancellationToken));
        }
        catch (Win32Exception)
        {
            throw CreateSdkException(string.Empty);
        }
    }

    /// <summary>
    ///     Selects the errors in the output of a failed build.
    /// </summary>
    /// <returns>The file, the line, the column, and the message of each error, or the whole output if it contains no error in the format of MSBuild.</returns>
    private static string GetErrors(string output)
    {
        var errors = ErrorPattern.Matches(output).Select(static match => match.Groups["error"].Value).Distinct().ToArray();

        return errors.Length > 0 ? string.Join(Environment.NewLine, errors) : output.Trim();
    }

    private static CommandException CreateSdkException(string details)
    {
        return new CommandException($"A script requires the .NET SDK {MinSdkVersion} or later. Install it with 'winget install Microsoft.DotNet.SDK.{MinSdkVersion}'.{details}");
    }

    [GeneratedRegex(@"^\s*(?<error>\S.*?: error .*?)(?: \[[^\]\r\n]*\])?\r?$", RegexOptions.Multiline)]
    private static partial Regex ErrorPattern { get; }
}
