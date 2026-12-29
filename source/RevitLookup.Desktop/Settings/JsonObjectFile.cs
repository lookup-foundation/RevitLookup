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

using System.Text.Json;
using System.Text.Json.Nodes;

namespace RevitLookup.Desktop.Settings;

/// <summary>
///     Reads and writes a file with a JSON object that several processes use.
/// </summary>
internal static class JsonObjectFile
{
    /// <summary>
    ///     Reads the object.
    /// </summary>
    /// <param name="path">The path of the file.</param>
    /// <returns>The object with all fields of the file.</returns>
    /// <exception cref="JsonException">The content isn't a JSON object, or two fields of an object have the same name.</exception>
    public static JsonObject Read(string path)
    {
        // Another process can replace the file during the read
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

        return JsonNode.Parse(stream, documentOptions: new JsonDocumentOptions { AllowDuplicateProperties = false }) as JsonObject ?? throw new JsonException("The content must be a JSON object.");
    }

    /// <summary>
    ///     Writes the object and creates the folder of the file.
    /// </summary>
    /// <param name="path">The path of the file.</param>
    /// <param name="fields">The object.</param>
    /// <param name="overwrite"><see langword="true" /> to replace an existing file; <see langword="false" /> to throw an <see cref="IOException" /> for it.</param>
    public static void Write(string path, JsonObject fields, bool overwrite)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // The move creates the complete file in one step. The previous file remains if the process ends during the write.
        var temporaryPath = $"{path}.{Environment.ProcessId}.tmp";
        try
        {
            using (var stream = File.Create(temporaryPath))
            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                fields.WriteTo(writer);
            }

            File.Move(temporaryPath, path, overwrite);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
