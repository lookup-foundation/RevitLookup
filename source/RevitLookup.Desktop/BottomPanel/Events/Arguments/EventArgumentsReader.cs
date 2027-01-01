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

using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Sessions;
using StreamJsonRpc;

namespace RevitLookup.Desktop.BottomPanel.Events.Arguments;

/// <summary>
///     Reads the arguments of the events.
/// </summary>
/// <param name="objectReader">The requests to Revit.</param>
/// <param name="openObjects">The objects that the windows opened.</param>
/// <remarks>The caller owns the objects of a response and releases them through <see cref="OpenObjects" />.</remarks>
internal sealed class EventArgumentsReader(ObjectReader objectReader, OpenObjects openObjects)
{
    /// <summary>
    ///     Returns the reason why Revit can't return the arguments.
    /// </summary>
    /// <param name="exception">The exception of the request.</param>
    /// <returns>The text for the person.</returns>
    public static string GetFailureReason(Exception exception)
    {
        return (exception as RemoteRpcException)?.DeserializedErrorData switch
        {
            ObjectDeletedError or NotFoundError => "Revit released the arguments",
            DocumentClosedError => "The document is closed",
            _ => exception.Message
        };
    }

    /// <summary>
    ///     Reads the text that describes the arguments.
    /// </summary>
    /// <param name="objectId">The identifier of the arguments.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the text, or <see langword="null" /> if Revit has none for the class.
    /// </returns>
    public async Task<string?> DescribeAsync(string objectId, CancellationToken cancellationToken)
    {
        return (await objectReader.DescribeAsync([objectId], cancellationToken))[0].Description;
    }

    /// <summary>
    ///     Reads the values at paths.
    /// </summary>
    /// <param name="objectId">The identifier of the arguments.</param>
    /// <param name="paths">The paths from the arguments to the values.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the values in the order of <paramref name="paths" />.
    /// </returns>
    public async Task<IReadOnlyList<InspectedMember>> ReadAsync(string objectId, IReadOnlyList<string> paths, CancellationToken cancellationToken)
    {
        var values = new List<InspectedMember>(paths.Count);

        try
        {
            while (values.Count < paths.Count)
            {
                var portion = await objectReader.ReadAsync(objectId, paths.Skip(values.Count).ToArray(), cancellationToken);
                values.AddRange(portion.TakeWhile(value => value.State is not MemberState.Pending));
            }
        }
        catch
        {
            Release(values);
            throw;
        }

        return values;
    }

    /// <summary>
    ///     Releases the objects of values.
    /// </summary>
    /// <param name="values">The values.</param>
    public void Release(IEnumerable<InspectedMember> values)
    {
        openObjects.Release(values.Select(value => value.Value?.ObjectId).OfType<string>());
    }
}
