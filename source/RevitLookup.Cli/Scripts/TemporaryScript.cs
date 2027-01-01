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

namespace RevitLookup.Cli.Scripts;

/// <summary>
///     Represents a temporary file with the code of a script.
/// </summary>
internal sealed class TemporaryScript : IDisposable
{
    private readonly DirectoryInfo _folder;

    private TemporaryScript(DirectoryInfo folder)
    {
        _folder = folder;
        Path = System.IO.Path.Combine(folder.FullName, "Script.cs");
    }

    /// <summary>
    ///     Gets the full path of the file.
    /// </summary>
    public string Path { get; }

    /// <summary>
    ///     Writes the code to a new file.
    /// </summary>
    /// <param name="code">The C# code.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous write operation.
    ///     The task result contains the file that the caller deletes after the run.
    /// </returns>
    public static async Task<TemporaryScript> CreateAsync(string code, CancellationToken cancellationToken)
    {
        var script = new TemporaryScript(Directory.CreateTempSubdirectory("RevitLookup-"));

        try
        {
            await File.WriteAllTextAsync(script.Path, code, cancellationToken);

            return script;
        }
        catch
        {
            script.Dispose();
            throw;
        }
    }

    /// <inheritdoc />
    /// <remarks>Only the program and the .NET SDK open the file, and both close it before the script starts.</remarks>
    public void Dispose()
    {
        _folder.Delete(recursive: true);
    }
}
