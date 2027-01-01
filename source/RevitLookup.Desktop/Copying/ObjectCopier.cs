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

using System.Globalization;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.CommandLine;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Copying;

/// <summary>
///     Creates the texts of objects for the clipboard.
/// </summary>
/// <param name="objectReader">The requests to Revit.</param>
internal sealed class ObjectCopier(ObjectReader objectReader)
{
    /// <summary>
    ///     Selects the texts that at least one object has.
    /// </summary>
    /// <param name="objects">The objects.</param>
    /// <returns>The texts.</returns>
    public static CopyOptions GetOptions(IReadOnlyCollection<CopiedObject> objects)
    {
        IEnumerable<(CopyFormat Format, bool IsAvailable)> formats =
        [
            (CopyFormat.Path, objects.Any(item => item.Path is not null)),
            (CopyFormat.Command, objects.Any(item => item.Path is not null)),
            (CopyFormat.Code, objects.Any(item => item.Code is not null)),
            (CopyFormat.Id, objects.Any(item => item.Content.Element is not null)),
            (CopyFormat.ObjectName, objects.Count > 0),
            (CopyFormat.Json, objects.Count > 0)
        ];

        return new CopyOptions
        {
            Formats = [..formats.Where(item => item.IsAvailable).Select(item => item.Format)],
            RowCount = objects.Count,
            ObjectCount = objects.Count
        };
    }

    /// <summary>
    ///     Creates the text of objects.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <param name="objects">The objects in the order of the lines.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains one line for each object with this text, one terminal command for all objects, or a JSON array.
    /// </returns>
    /// <remarks>Only the JSON requires the values of the members.</remarks>
    public async Task<string> CreateAsync(CopyFormat format, IReadOnlyList<CopiedObject> objects, CancellationToken cancellationToken)
    {
        switch (format)
        {
            case CopyFormat.Command:
                return TerminalCommand.Create(objects.Select(item => item.Path).OfType<string>());
            case not CopyFormat.Json:
                return CopyText.Join(objects.Select(item => GetText(format, item)));
        }

        var texts = new List<string>(objects.Count);
        foreach (var item in objects)
        {
            var members = item.Content.Exception is null ? await objectReader.ReadAllAsync(item.Content.ObjectId, cancellationToken) : [];
            texts.Add(InspectionJson.FormatObject(item.Path, item.Content.ItemCount, item.Content.Exception, members.Select(member => (member.Path, member))));
        }

        return InspectionJson.FormatArray(texts);
    }

    private static string? GetText(CopyFormat format, CopiedObject item)
    {
        return format switch
        {
            CopyFormat.Path => item.Path,
            CopyFormat.Code => item.Code?.Text,
            CopyFormat.Id => item.Content.Element?.ElementId.ToString(CultureInfo.InvariantCulture),
            CopyFormat.ObjectName => item.Content.CompleteName,
            _ => null
        };
    }
}
