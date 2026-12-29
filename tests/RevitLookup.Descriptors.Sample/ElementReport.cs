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

using System.Diagnostics;
using System.IO;
using Autodesk.Revit.UI;
using LookupEngine.Abstractions.Decomposition;

namespace RevitLookup.Descriptors.Sample;

/// <summary>
///     Writes the members of the selected element to a text file and opens the file.
/// </summary>
internal static class ElementReport
{
    /// <summary>
    ///     Reads the first selected element and opens the report.
    /// </summary>
    /// <param name="document">The document with the selection.</param>
    /// <param name="descriptors">The descriptors of .NET and of the Revit API.</param>
    /// <param name="message">When this method returns, contains the reason if no element is selected.</param>
    /// <returns><see cref="Result.Succeeded" />, or <see cref="Result.Failed" /> if no element is selected.</returns>
    public static Result Open(UIDocument document, DescriptorMap descriptors, ref string message)
    {
        var elementId = document.Selection.GetElementIds().FirstOrDefault();
        if (elementId is null)
        {
            message = "Select an element and run the command again.";
            return Result.Failed;
        }

        var path = Path.ChangeExtension(Path.GetTempFileName(), ".txt");
        File.WriteAllLines(path, ElementReader.Read(document.Document.GetElement(elementId), descriptors));
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });

        return Result.Succeeded;
    }
}
