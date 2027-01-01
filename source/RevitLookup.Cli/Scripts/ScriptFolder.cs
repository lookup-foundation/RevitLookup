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
///     Represents a temporary folder with the files of a script.
/// </summary>
internal sealed class ScriptFolder : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("RevitLookup-");

    private ScriptFolder()
    {
    }

    /// <summary>
    ///     Gets the full path of the folder.
    /// </summary>
    public string Path => _folder.FullName;

    /// <summary>
    ///     Creates a folder and writes its files.
    /// </summary>
    /// <typeparam name="TResult">The type of the object that deletes the folder after the run.</typeparam>
    /// <param name="writeFiles">The function that writes the files to the new folder.</param>
    /// <returns>
    ///     A task that represents the asynchronous write operation.
    ///     The task result contains the result of <paramref name="writeFiles" />.
    /// </returns>
    /// <exception cref="CommandException">The operating system rejected the folder or a file.</exception>
    /// <remarks>If the function fails, the method deletes the folder.</remarks>
    public static async Task<TResult> CreateAsync<TResult>(Func<ScriptFolder, Task<TResult>> writeFiles)
    {
        ScriptFolder? folder = null;

        try
        {
            folder = new ScriptFolder();

            return await writeFiles(folder);
        }
        catch (Exception exception)
        {
            folder?.Dispose();

            if (exception is IOException or UnauthorizedAccessException)
            {
                throw new CommandException($"Can't write the files of the script. {exception.Message}");
            }

            throw;
        }
    }

    /// <inheritdoc />
    /// <remarks>If another program uses the folder, the folder remains.</remarks>
    public void Dispose()
    {
        try
        {
            _folder.Delete(recursive: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Revit locks the native libraries of a script until the runtime unloads the script
        }
    }
}
