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

using Avalonia;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Tools;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;

namespace RevitLookup.Desktop.Inspector;

/// <summary>
///     Reads and changes the objects of Revit, their members, and their items.
/// </summary>
/// <param name="inspection">The contract that reads the objects.</param>
/// <param name="editing">The contract that changes the model.</param>
/// <param name="tools">The contract that runs the commands of the objects.</param>
/// <param name="selection">The contract that changes the selection in Revit.</param>
/// <param name="requests">The requests that wait for the end of a dialog or a command in Revit.</param>
/// <param name="openObjects">The objects that the windows opened.</param>
/// <param name="descriptions">The descriptions of the objects.</param>
/// <param name="generalSettings">The settings with the units of the values.</param>
/// <remarks>The caller owns the objects of a response and releases them through <see cref="OpenObjects" />.</remarks>
internal sealed class ObjectReader(IInspection inspection, IEditing editing, ITools tools, ISelection selection, RevitRequests requests, OpenObjects openObjects, ObjectDescriptions descriptions, SettingsFile<GeneralSettings> generalSettings)
{
    /// <summary>
    ///     The number of the first items that describe a collection in one row.
    /// </summary>
    private const int MaxItemCount = 3;

    /// <summary>
    ///     The number of the characters that the view of a text shows in one row.
    /// </summary>
    private const int MaxTextLength = 1000;

    private static readonly MemberFilter AllMembers = new()
    {
        IncludeFields = true,
        IncludePrivateMembers = true,
        IncludeRootMembers = true,
        IncludeStaticMembers = true,
        IncludeUnsupported = true
    };

    /// <summary>
    ///     The time that one request can occupy the thread of Revit.
    /// </summary>
    /// <remarks>An application that works for 50 milliseconds at most responds to an input within <see href="https://web.dev/articles/rail">100 milliseconds</see>.</remarks>
    public static TimeSpan PortionTime { get; } = TimeSpan.FromMilliseconds(50);

    /// <summary>
    ///     An event that is raised when <see cref="IsWaiting" /> changes.
    /// </summary>
    public event EventHandler? IsWaitingChanged
    {
        add => requests.IsWaitingChanged += value;
        remove => requests.IsWaitingChanged -= value;
    }

    /// <summary>
    ///     Gets a value indicating whether a request waits for the end of a dialog or a command in Revit.
    /// </summary>
    public bool IsWaiting => requests.IsWaiting;

    /// <summary>
    ///     Gets the number of digits after the point that the settings select, or <see langword="null" /> for all digits.
    /// </summary>
    public int? DecimalDigitCount => generalSettings.Current.DecimalDigitCount;

    /// <summary>
    ///     Opens the object at a path.
    /// </summary>
    /// <param name="path">The path, for example <c>850211.Category.LineColor</c>.</param>
    /// <param name="documentId">The identifier of the document, or <see langword="null" /> for the active document.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous opening.
    ///     The task result contains the object.
    /// </returns>
    public async Task<InspectedObject> OpenAsync(string path, string? documentId, CancellationToken cancellationToken)
    {
        var request = new OpenObjectRequest { Path = path, DocumentId = documentId, Units = generalSettings.Current.UnitSystem };
        var inspectedObject = await requests.SendAsync(token => inspection.OpenAsync(request, token), cancellationToken);
        Receive([inspectedObject.ObjectId], cancellationToken);

        return inspectedObject;
    }

    /// <summary>
    ///     Reads the names, the descriptions, and the types of objects.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="timer">The timer of the response, or <see langword="null" />.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the objects in the order of <paramref name="objectIds" />.
    /// </returns>
    public Task<IReadOnlyList<InspectedObject>> DescribeAsync(IReadOnlyList<string> objectIds, CancellationToken cancellationToken, ResponseTimer? timer = null)
    {
        return requests.SendAsync(token => descriptions.ReadAsync(objectIds, token, timer), cancellationToken);
    }

    /// <summary>
    ///     Reads the declarations of the members of an object.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the members without values, first of the base classes and then of the class of the object.
    /// </returns>
    public async Task<IReadOnlyList<InspectedMember>> GetMembersAsync(string objectId, CancellationToken cancellationToken)
    {
        var request = new GetMembersRequest { ObjectId = objectId, Filter = AllMembers };
        var result = await requests.SendAsync(token => inspection.GetMembersAsync(request, token), cancellationToken);

        return result.Members;
    }

    /// <summary>
    ///     Reads the parameters of an element that a collection contains.
    /// </summary>
    /// <param name="objectId">The identifier of the collection.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the parameters without values, or an empty list if the collection contains other objects.
    /// </returns>
    /// <remarks>Revit finds the parameters during <see cref="GetItemsAsync" /> or a <see cref="DescribeAsync" /> that requests only the collection.</remarks>
    public async Task<IReadOnlyList<InspectedMember>> GetParametersAsync(string objectId, CancellationToken cancellationToken)
    {
        return [..(await GetMembersAsync(objectId, cancellationToken)).Where(member => member.Kind is MemberKind.Parameter)];
    }

    /// <summary>
    ///     Reads the items of a collection.
    /// </summary>
    /// <param name="objectId">The identifier of the collection.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the identifiers of all items and their kind.
    /// </returns>
    public async Task<GetItemsResult> GetItemsAsync(string objectId, CancellationToken cancellationToken)
    {
        var request = new GetItemsRequest { ObjectId = objectId };
        var result = await requests.SendAsync(token => inspection.GetItemsAsync(request, token), cancellationToken);
        Receive(result.ObjectIds, cancellationToken);

        return result;
    }

    /// <summary>
    ///     Reads the values of members within <see cref="PortionTime" />.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="memberPaths">The paths from the object to the members.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the members in the order of <paramref name="memberPaths" />.
    /// </returns>
    /// <remarks>Revit reads at least one member. The members after the end of the time have the state <see cref="MemberState.Pending" />.</remarks>
    public Task<IReadOnlyList<InspectedMember>> ReadAsync(string objectId, IReadOnlyList<string> memberPaths, CancellationToken cancellationToken)
    {
        return ReadAsync(objectId, memberPaths, MaxTextLength, cancellationToken);
    }

    /// <summary>
    ///     Reads the values of all members that Revit calls itself.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the public members with their complete texts. If several members have the same path, it contains the first one.
    /// </returns>
    /// <remarks>Each request takes <see cref="PortionTime" /> at most. The values in the result don't open.</remarks>
    public async Task<IReadOnlyList<InspectedMember>> ReadAllAsync(string objectId, CancellationToken cancellationToken)
    {
        var members = new Dictionary<string, InspectedMember>();
        IReadOnlyList<string>? memberPaths = null;

        do
        {
            var portion = await ReadAsync(objectId, memberPaths, int.MaxValue, cancellationToken);
            openObjects.Release(portion.Select(member => member.Value?.ObjectId).OfType<string>());

            foreach (var member in portion.Where(member => members.GetValueOrDefault(member.Path) is null or { State: MemberState.Pending }))
            {
                members[member.Path] = member;
            }

            memberPaths = members.Where(item => item.Value.State is MemberState.Pending).Select(item => item.Key).ToArray();
        } while (memberPaths.Count > 0);

        return members.Values.Where(member => member.State is MemberState.Evaluated or MemberState.Failed).ToArray();
    }

    /// <summary>
    ///     Reads the members of several objects for a comparison of their values.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    /// <param name="memberPaths">The paths of the members, or <see langword="null" /> for the public members that Revit calls itself.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="timer">The timer of the response, or <see langword="null" />.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the members of each object. The members of the last objects have no values if Revit reads the first ones longer than <see cref="PortionTime" />.
    /// </returns>
    /// <remarks>The window releases the objects of the values at once, because a comparison contains only their texts.</remarks>
    public async Task<IReadOnlyList<InspectedMembers>> CompareAsync(IReadOnlyList<string> objectIds, IReadOnlyList<string>? memberPaths, CancellationToken cancellationToken, ResponseTimer? timer = null)
    {
        var objects = await ReadAsync(objectIds, memberPaths, cancellationToken, timer);
        openObjects.Release(GetValueIds(objects));

        return objects;
    }

    /// <summary>
    ///     Reads the remaining members of an object for a comparison of their values.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="memberPaths">The paths of the members.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="timer">The timer of the response, or <see langword="null" />.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the members in the order of <paramref name="memberPaths" />.
    /// </returns>
    public async Task<IReadOnlyList<InspectedMember>> CompareAsync(string objectId, IReadOnlyList<string> memberPaths, CancellationToken cancellationToken, ResponseTimer? timer = null)
    {
        return (await CompareAsync([objectId], memberPaths, cancellationToken, timer))[0].Members;
    }

    /// <summary>
    ///     Reads the values of one member of several objects within <see cref="PortionTime" />.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    /// <param name="memberPath">The path from each object to the member.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the values of the first objects, at least one. A member that threw an exception has no value.
    /// </returns>
    /// <remarks>The caller releases the objects of the values.</remarks>
    public async Task<IReadOnlyList<InspectedValue?>> ReadValuesAsync(IReadOnlyList<string> objectIds, string memberPath, CancellationToken cancellationToken)
    {
        return [..SelectRead(await ReadAsync(objectIds, [memberPath], cancellationToken)).Select(static item => item.Members[0].Value)];
    }

    /// <summary>
    ///     Reads a member with the full text of its value.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="memberPath">The path from the object to the member.</param>
    /// <param name="textLength">The number of the characters in the text.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the text, or <see langword="null" /> if the member returned another value.
    /// </returns>
    public async Task<string?> ReadTextAsync(string objectId, string memberPath, int textLength, CancellationToken cancellationToken)
    {
        var value = (await ReadAsync(objectId, [memberPath], textLength, cancellationToken))[0].Value;
        openObjects.Release(value?.ObjectId is { } valueId ? [valueId] : []);

        return (value as TextValue)?.Text;
    }

    /// <summary>
    ///     Reads the data of the picture of an object.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="maxImageSize">The size that the pixels of an image don't exceed.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the data of the picture.
    /// </returns>
    public Task<ObjectPreview> GetPreviewAsync(string objectId, PixelSize maxImageSize, CancellationToken cancellationToken)
    {
        var request = new GetPreviewRequest { ObjectId = objectId, MaxWidthPixels = maxImageSize.Width, MaxHeightPixels = maxImageSize.Height, Units = generalSettings.Current.UnitSystem };

        return requests.SendAsync(token => inspection.GetPreviewAsync(request, token), cancellationToken);
    }

    /// <summary>
    ///     Converts a number without a unit to the quantities that it can mean.
    /// </summary>
    /// <param name="objectId">The identifier of the object whose member returned the number.</param>
    /// <param name="number">The finite number in the internal units of Revit.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous conversion.
    ///     The task result contains the number as a length, an area, a volume, and an angle.
    /// </returns>
    public Task<ConvertNumberResult> ConvertAsync(string objectId, double number, CancellationToken cancellationToken)
    {
        var request = new ConvertNumberRequest { ObjectId = objectId, Value = number, Units = generalSettings.Current.UnitSystem };

        return requests.SendAsync(token => inspection.ConvertAsync(request, token), cancellationToken);
    }

    /// <summary>
    ///     Runs a command of an object.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="actionId">The identifier of the command.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous run.
    ///     The task result contains the identifiers of the objects that the command returned.
    /// </returns>
    public async Task<IReadOnlyList<string>> RunActionAsync(string objectId, string actionId, CancellationToken cancellationToken)
    {
        var request = new RunActionRequest { ObjectId = objectId, ActionId = actionId };
        var result = await requests.SendAsync(token => tools.RunActionAsync(request, token), cancellationToken);
        Receive(result.ObjectIds, cancellationToken);

        return result.ObjectIds;
    }

    /// <summary>
    ///     Selects elements in Revit.
    /// </summary>
    /// <param name="objectIds">The identifiers of the elements.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous selection.</returns>
    public Task SelectAsync(IReadOnlyList<string> objectIds, CancellationToken cancellationToken)
    {
        return requests.SendAsync(token => selection.SelectAsync(new SelectObjectsRequest { ObjectIds = objectIds }, token), cancellationToken);
    }

    /// <summary>
    ///     Moves the active view of Revit to elements.
    /// </summary>
    /// <param name="objectIds">The identifiers of the elements.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public Task ShowAsync(IReadOnlyList<string> objectIds, CancellationToken cancellationToken)
    {
        return requests.SendAsync(token => selection.ShowAsync(new ShowObjectsRequest { ObjectIds = objectIds }, token), cancellationToken);
    }

    /// <summary>
    ///     Evaluates a member.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="member">The declaration of the member.</param>
    /// <param name="arguments">The texts of the arguments in the order of the parameters.</param>
    /// <param name="isInTransaction"><see langword="true" /> to evaluate the member in a transaction; otherwise, <see langword="false" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous evaluation.
    ///     The task result contains the member with its value or its exception.
    /// </returns>
    /// <remarks>The result contains the complete text, because another request for the text repeats the call.</remarks>
    public async Task<InspectedMember> EvaluateAsync(string objectId, InspectedMember member, IReadOnlyList<string> arguments, bool isInTransaction, CancellationToken cancellationToken)
    {
        var request = new EvaluateMemberRequest
        {
            ObjectId = objectId,
            MemberName = member.Name,
            ParameterTypes = [..(member.Parameters ?? []).Select(static parameter => parameter.Type)],
            Arguments = arguments,
            IsInTransaction = isInTransaction,
            MaxItemCount = MaxItemCount,
            MaxTextLength = int.MaxValue,
            Units = generalSettings.Current.UnitSystem
        };
        var evaluatedMember = await requests.SendAsync(token => inspection.EvaluateAsync(request, token), cancellationToken);
        Receive(evaluatedMember.Value?.ObjectId is { } valueId ? [valueId] : [], cancellationToken);

        return evaluatedMember;
    }

    /// <summary>
    ///     Writes new values of one member in one transaction.
    /// </summary>
    /// <param name="changes">The values of the objects.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous writing.
    ///     The task result contains the member of each object after the transaction.
    /// </returns>
    /// <remarks>If Revit rejects one value, the model has all previous values.</remarks>
    public async Task<IReadOnlyList<InspectedMembers>> WriteAsync(IReadOnlyList<MemberChange> changes, CancellationToken cancellationToken)
    {
        var request = new WriteMembersRequest { Changes = changes, MaxItemCount = MaxItemCount, MaxTextLength = MaxTextLength };
        var result = await requests.SendAsync(token => editing.WriteAsync(request, token), cancellationToken);
        openObjects.Add(result.Objects.SelectMany(item => item.Members).Select(member => member.Value?.ObjectId).OfType<string>().ToArray());

        // The response contains the units of the project
        return generalSettings.Current.UnitSystem is not UnitSystem.Project && result.Objects.Any(item => item.Members.Any(member => member.Value is QuantityValue))
            ? await ReadQuantitiesAsync([..changes.Select(change => change.ObjectId)], changes[0].MemberPath, CancellationToken.None)
            : result.Objects;
    }

    /// <summary>
    ///     Deletes elements and the elements that depend on them in one transaction.
    /// </summary>
    /// <param name="objectIds">The identifiers of the elements.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous deletion.</returns>
    /// <remarks>If Revit rejects the deletion of one element, the model has all of them.</remarks>
    public Task DeleteAsync(IReadOnlyList<string> objectIds, CancellationToken cancellationToken)
    {
        return requests.SendAsync(token => editing.DeleteAsync(new DeleteElementsRequest { ObjectIds = objectIds }, token), cancellationToken);
    }

    private async Task<IReadOnlyList<InspectedMembers>> ReadQuantitiesAsync(IReadOnlyList<string> objectIds, string memberPath, CancellationToken cancellationToken)
    {
        var objects = new List<InspectedMembers>(objectIds.Count);

        while (objects.Count < objectIds.Count)
        {
            var portion = await CompareAsync([..objectIds.Skip(objects.Count)], [memberPath], cancellationToken);
            objects.AddRange(SelectRead(portion));
        }

        return objects;
    }

    private static IEnumerable<InspectedMembers> SelectRead(IReadOnlyList<InspectedMembers> objects)
    {
        return objects.TakeWhile(item => item.Members.All(member => member.State is not MemberState.Pending));
    }

    private async Task<IReadOnlyList<InspectedMembers>> ReadAsync(IReadOnlyList<string> objectIds, IReadOnlyList<string>? memberPaths, CancellationToken cancellationToken, ResponseTimer? timer = null)
    {
        var request = new ReadMembersRequest
        {
            ObjectIds = objectIds,
            MemberPaths = memberPaths,
            MaxItemCount = 0,
            MaxTextLength = MaxTextLength,
            TimeLimitMilliseconds = (int)PortionTime.TotalMilliseconds,
            Units = generalSettings.Current.UnitSystem
        };
        var result = await requests.SendAsync(token =>
        {
            var reading = inspection.ReadMembersAsync(request, token);

            return timer?.MeasureAsync(reading) ?? reading;
        }, cancellationToken);
        Receive(GetValueIds(result.Objects), cancellationToken);

        return result.Objects;
    }

    private static string[] GetValueIds(IReadOnlyList<InspectedMembers> objects)
    {
        return [..objects.SelectMany(item => item.Members).Select(member => member.Value?.ObjectId).OfType<string>()];
    }

    private async Task<IReadOnlyList<InspectedMember>> ReadAsync(string objectId, IReadOnlyList<string>? memberPaths, int maxTextLength, CancellationToken cancellationToken)
    {
        var request = new ReadMembersRequest
        {
            ObjectIds = [objectId],
            MemberPaths = memberPaths,
            MaxItemCount = MaxItemCount,
            MaxTextLength = maxTextLength,
            TimeLimitMilliseconds = (int)PortionTime.TotalMilliseconds,
            Units = generalSettings.Current.UnitSystem
        };
        var result = await requests.SendAsync(token => inspection.ReadMembersAsync(request, token), cancellationToken);
        var members = result.Objects[0].Members;
        Receive(members.Select(member => member.Value?.ObjectId).OfType<string>().ToArray(), cancellationToken);

        return members;
    }

    // A response can arrive after the cancellation, and its objects have no owner then
    private void Receive(IReadOnlyCollection<string> objectIds, CancellationToken cancellationToken)
    {
        openObjects.Add(objectIds);

        if (cancellationToken.IsCancellationRequested)
        {
            openObjects.Release(objectIds);
            cancellationToken.ThrowIfCancellationRequested();
        }
    }
}
