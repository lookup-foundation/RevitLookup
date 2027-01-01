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

using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Objects.Copying;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Windows;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Inspector.Paths;

/// <summary>
///     Opens the objects on a path one after another, as a person opens them in the list.
/// </summary>
/// <param name="objectReader">The requests to Revit.</param>
/// <param name="openObjects">The objects that the windows opened.</param>
/// <param name="session">The session with the version of Revit.</param>
/// <param name="document">The document of the window.</param>
/// <remarks>The path starts in the document of the window, or in the active document if the window has none.</remarks>
internal sealed class PathReader([FromKeyedServices] ObjectReader objectReader, OpenObjects openObjects, RevitSession session, WindowDocument document)
{
    /// <summary>
    ///     Determines whether Revit finds the first object of a path.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result is <see langword="true" /> if Revit has the object; otherwise, <see langword="false" />.
    /// </returns>
    public async Task<bool> HasStartAsync(ValuePath path, CancellationToken cancellationToken)
    {
        try
        {
            var start = await objectReader.OpenAsync(path.Start, document.Id, cancellationToken);
            openObjects.Release([start.ObjectId]);

            return true;
        }
        catch (RemoteRpcException exception) when (exception.DeserializedErrorData is NotFoundError or DocumentClosedError or ObjectDeletedError)
        {
            return false;
        }
    }

    /// <summary>
    ///     Opens the objects on a path.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the objects, or <see langword="null" /> if a step has no value.
    /// </returns>
    /// <remarks>The caller disposes the result.</remarks>
    public async Task<ResolvedPath?> ReadAsync(ValuePath path, CancellationToken cancellationToken)
    {
        ResolvedPath? resolvedPath = null;

        try
        {
            resolvedPath = new ResolvedPath(await objectReader.OpenAsync(path.Start, document.Id, cancellationToken), openObjects);

            if (await ReadAsync(path, resolvedPath, cancellationToken))
            {
                return resolvedPath;
            }
        }
        catch (Exception exception)
        {
            resolvedPath?.Dispose();

            if (exception is RemoteRpcException { DeserializedErrorData: NotFoundError })
            {
                return null;
            }

            throw;
        }

        resolvedPath.Dispose();

        return null;
    }

    private async Task<bool> ReadAsync(ValuePath path, ResolvedPath resolvedPath, CancellationToken cancellationToken)
    {
        var owner = resolvedPath.Start;
        var code = CodeExpression.CreateStart(owner, session.RevitVersion);
        resolvedPath.Add(new ObjectTarget { ObjectId = owner.ObjectId, Name = InspectorTarget.GetName(owner), DocumentId = owner.Element?.DocumentId, Code = code, Path = owner.Path });

        for (var position = 0; position < path.Steps.Count; position++)
        {
            var step = path.Steps[position];
            var stepPath = ValuePath.IsItem(step) ? $"{owner.Path}{step}" : $"{owner.Path}.{step}";
            var documentId = owner.Element?.DocumentId ?? resolvedPath.Targets[^1].DocumentId;
            InspectorTarget? target;

            if (ValuePath.IsItem(step))
            {
                var itemCode = int.TryParse(step.AsSpan(1..^1), out var index) ? code?.CreateItem(index, owner) : null;
                var item = await OpenAsync(stepPath, resolvedPath, documentId, cancellationToken);

                if (item.Exception is not null)
                {
                    resolvedPath.FailedVariant = item;

                    return position == path.Steps.Count - 1;
                }

                target = CreateTarget(item, itemCode);
            }
            else if (ValuePath.IsElementId(step))
            {
                target = CreateTarget(await OpenAsync(stepPath, resolvedPath, documentId, cancellationToken), code: null);
            }
            else
            {
                var member = (await objectReader.ReadAsync(owner.ObjectId, [step], cancellationToken))[0];
                if (member.Exception?.Type == typeof(MissingMemberException).FullName)
                {
                    return false;
                }

                if (member.Value?.ObjectId is { } valueId)
                {
                    resolvedPath.RegisterForDispose(valueId);
                }

                var source = CopiedObject.Create(owner, session, documentId, hasPath: true, code);
                if (member.Kind is MemberKind.Parameter && await OpenParametersAsync(source, step[..step.IndexOf('[')], resolvedPath, cancellationToken) is { } parameters)
                {
                    resolvedPath.Add(parameters with { DocumentId = documentId, Path = stepPath[..stepPath.LastIndexOf('[')] });
                }

                var memberCode = CodeExpression.CreateMember(code, owner, member, isHidden: false);
                var opensByPath = member.Value?.CanOpenByPath is true || member.Kind is MemberKind.Parameter && position < path.Steps.Count - 1;
                target = opensByPath ? CreateTarget(await OpenAsync(stepPath, resolvedPath, documentId, cancellationToken), memberCode) with { Name = member.DisplayName } : InspectorTarget.Create(member, memberCode, source);

                if (target is null)
                {
                    resolvedPath.Member = member;

                    return position == path.Steps.Count - 1;
                }
            }

            resolvedPath.Add(target with { DocumentId = documentId, Path = stepPath });

            if (position < path.Steps.Count - 1)
            {
                owner = (await objectReader.DescribeAsync(target.ObjectIds, cancellationToken))[0];
                code = CodeExpression.CreateStart(owner, session.RevitVersion) ?? (target is ObjectTarget ? target.Code?.CreateObject(owner) : target.Code);
            }
        }

        return true;
    }

    /// <summary>
    ///     Opens the list from which a person selects a parameter.
    /// </summary>
    private async Task<InspectorTarget?> OpenParametersAsync(CopiedObject element, string memberName, ResolvedPath resolvedPath, CancellationToken cancellationToken)
    {
        var member = (await objectReader.ReadAsync(element.Content.ObjectId, [memberName], cancellationToken))[0];
        if (member.Value?.ObjectId is { } valueId)
        {
            resolvedPath.RegisterForDispose(valueId);
        }

        if (InspectorTarget.Create(member, CodeExpression.CreateMember(element.Code, element.Content, member, isHidden: false), element) is not CollectionTarget collection)
        {
            return null;
        }

        await objectReader.DescribeAsync([collection.ObjectId], cancellationToken);
        var parameters = await objectReader.GetParametersAsync(collection.ObjectId, cancellationToken);

        return collection.CreateParameters(parameters) ?? (InspectorTarget)collection;
    }

    private async Task<InspectedObject> OpenAsync(string path, ResolvedPath resolvedPath, string? documentId, CancellationToken cancellationToken)
    {
        var inspectedObject = await objectReader.OpenAsync(path, documentId, cancellationToken);
        resolvedPath.RegisterForDispose(inspectedObject.ObjectId);

        return inspectedObject;
    }

    private static ObjectTarget CreateTarget(InspectedObject inspectedObject, CodeExpression? code)
    {
        return new ObjectTarget { ObjectId = inspectedObject.ObjectId, Name = inspectedObject.Name, Code = code };
    }
}
