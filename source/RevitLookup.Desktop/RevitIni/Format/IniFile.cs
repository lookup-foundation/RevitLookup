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

namespace RevitLookup.Desktop.RevitIni.Format;

/// <summary>
///     Represents the file <c>Revit.ini</c> of the user.
/// </summary>
/// <param name="path">The path of the file.</param>
/// <remarks>Revit and other programs also change the file.</remarks>
internal sealed class IniFile(string path)
{
    /// <summary>
    ///     Gets the path of the file.
    /// </summary>
    public string Path { get; } = path;

    /// <summary>
    ///     Reads the file.
    /// </summary>
    /// <returns>The document.</returns>
    /// <exception cref="IniFileException">The file is missing, blocked, or damaged.</exception>
    public IniDocument Read()
    {
        try
        {
            // Another program can replace the file during the reading. A program that writes to the file blocks the reading.
            using var stream = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            var content = new byte[stream.Length];
            stream.ReadExactly(content);

            return IniDocument.Decode(content);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new IniFileException("Revit.ini is missing. Revit creates the file at its next start.", exception);
        }
        catch (DecoderFallbackException exception)
        {
            throw new IniFileException("Revit.ini contains damaged characters. Restore the file from a copy, or delete it and restart Revit.", exception);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new IniFileException("Another program blocks Revit.ini. Close the program and return to this window.", exception);
        }
    }

    /// <summary>
    ///     Replaces the content of the file.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="backupPath">The path of a copy with the previous content, or <see langword="null" /> to create no copy.</param>
    /// <exception cref="IniFileException">The file is read-only or blocked, or its encoding has no code for a character.</exception>
    public void Write(IniDocument document, string? backupPath)
    {
        try
        {
            // A move over a symbolic link replaces the link, not its target
            var targetPath = File.ResolveLinkTarget(Path, returnFinalTarget: true)?.FullName ?? Path;
            var content = document.Encode();

            if (new FileInfo(targetPath).IsReadOnly)
            {
                throw new IniFileException("Revit.ini is read-only. Clear the check box Read-only in the properties of the file and change the entry again.");
            }

            if (backupPath is not null)
            {
                File.Copy(targetPath, backupPath);
            }

            Replace(targetPath, content);
        }
        catch (EncoderFallbackException exception)
        {
            throw new IniFileException("The encoding of Revit.ini has no code for a character of this text. Use other characters.", exception);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new IniFileException("Another program blocks Revit.ini, or the file requires other permissions. Close the program or change the permissions, and change the entry again.", exception);
        }
    }

    private static void Replace(string path, byte[] content)
    {
        // Revit can read the file at any time. The move replaces the whole file at once, and the copy has the permissions of the file.
        var temporaryPath = $"{path}.{Environment.ProcessId}.tmp";
        try
        {
            File.Copy(path, temporaryPath, overwrite: true);
            File.WriteAllBytes(temporaryPath, content);
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
