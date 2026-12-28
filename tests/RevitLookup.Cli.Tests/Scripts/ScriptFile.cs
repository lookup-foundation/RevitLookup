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

namespace RevitLookup.Cli.Tests.Scripts;

/// <summary>
///     Represents a folder with the source file of a script.
/// </summary>
internal sealed class ScriptFile : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("RevitLookup tests-");

    /// <summary>
    ///     Initializes a new instance of the <see cref="ScriptFile" /> class.
    /// </summary>
    /// <param name="source">The C# code.</param>
    /// <param name="name">The name of the file.</param>
    public ScriptFile(string source, string name = "check walls.cs")
    {
        Path = GetPath(name);
        Write(source);
    }

    /// <summary>
    ///     Gets the path of the source file. The name of its folder contains a space.
    /// </summary>
    public string Path { get; }

    /// <summary>
    ///     Replaces the code of the script.
    /// </summary>
    /// <param name="source">The C# code.</param>
    public void Write(string source)
    {
        File.WriteAllText(Path, source);
    }

    /// <summary>
    ///     Selects nuget.org as the only source of packages.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous write operation.</returns>
    /// <remarks>The settings of the account can contain a source that requires a credential.</remarks>
    public Task WriteNuGetSettingsAsync(CancellationToken cancellationToken)
    {
        return File.WriteAllTextAsync(GetPath("nuget.config"), """
            <configuration>
                <packageSources>
                    <clear/>
                    <add key="nuget.org" value="https://api.nuget.org/v3/index.json"/>
                </packageSources>
            </configuration>
            """, cancellationToken);
    }

    /// <summary>
    ///     Gets the path of another file next to the script.
    /// </summary>
    /// <param name="name">The name of the file.</param>
    /// <returns>The full path.</returns>
    public string GetPath(string name)
    {
        return System.IO.Path.Combine(_folder.FullName, name);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _folder.Delete(recursive: true);
    }
}
