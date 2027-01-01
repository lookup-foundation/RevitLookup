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
using LookupEngine;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Enums;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Objects;

namespace RevitLookup.Backend.Inspection.Paths;

/// <summary>
///     Reads the values on a path one after another.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="revitObjects">The objects of Revit.</param>
/// <param name="elements">The elements of the documents.</param>
/// <param name="paths">The paths of the objects.</param>
/// <param name="composer">The reader of the objects.</param>
/// <param name="members">The members of the object at the start of the path.</param>
/// <param name="steps">The steps from the object.</param>
internal sealed class PathReader<TDocument>(IRevitObjects<TDocument> revitObjects, IRevitElements<TDocument> elements, ObjectPaths<TDocument> paths, ObjectComposer<TDocument> composer, MemberList<TDocument> members, IReadOnlyList<PathStep> steps) where TDocument : class
{
    private MemberList<TDocument> _members = members;
    private int _position;

    /// <summary>
    ///     Gets the object that the last step read.
    /// </summary>
    public InspectedSource<TDocument> Source => _members.Source;

    /// <summary>
    ///     Gets the object whose member is <see cref="Member" />.
    /// </summary>
    public InspectedSource<TDocument> Owner { get; private set; } = members.Source;

    /// <summary>
    ///     Gets the member that the last step read, or <see langword="null" /> if no step was read or its object has no such member.
    /// </summary>
    public DecomposedMember? Member { get; private set; }

    /// <summary>
    ///     Gets the text that leads from <see cref="Owner" /> to the value of <see cref="Member" />.
    /// </summary>
    /// <remarks>The text contains the name of a variant, although a path also selects a variant by its index.</remarks>
    public string StepText { get; private set; } = string.Empty;

    /// <summary>
    ///     Gets the step that has no object, or <see langword="null" /> if each read step has one.
    /// </summary>
    public PathStep? MissingStep { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the path has a further step.
    /// </summary>
    public bool HasNextStep => _position < steps.Count;

    /// <summary>
    ///     Reads the value of the next step.
    /// </summary>
    /// <remarks>
    ///     A step without an object ends the path.
    ///     The reader calls neither a deferred member, a disabled member, nor a generic method.
    /// </remarks>
    public void ReadNext()
    {
        if (!HasNextStep)
        {
            return;
        }

        var step = steps[_position];

        if (step is ItemStep key && key.IsKey(Member?.Value.Description))
        {
            _position++;

            return;
        }

        Owner = Source;
        Member = ReadMember(step);
        StepText = step switch
        {
            MemberStep when Member is not null => Member.PathStep,
            ItemStep item when ItemPathSteps.Create(Owner.Value) is var itemSteps && itemSteps.FindIndex(item) is { } index => itemSteps.Format(index),
            _ => step.ToString()
        };

        if (Member is not { State: MemberState.Evaluated, Value.RawValue: { } value })
        {
            MissingStep = step;
            _position = steps.Count;

            return;
        }

        var source = new InspectedSource<TDocument>(value, revitObjects.GetDocument(value) ?? Owner.Document, paths.GetStart(value) ?? $"{Owner.Path}{StepText}")
        {
            DeclaredType = Member.MemberInfo?.GetValueType(),
            Description = Member.Value.Description
        };

        _members = new MemberList<TDocument>(composer, source);
        _position++;
    }

    /// <summary>
    ///     Reads the values of all remaining steps.
    /// </summary>
    /// <returns>The steps of the request, one between two values.</returns>
    public IEnumerable<object?> ReadToEnd()
    {
        ReadNext();

        while (HasNextStep)
        {
            yield return null;
            ReadNext();
        }
    }

    private DecomposedMember? ReadMember(PathStep step)
    {
        if (step is ItemStep)
        {
            return composer.ReadItem(revitObjects.GetItemSource(Source.Value), Source.Document, MemberPath.Parse(step.ToString()));
        }

        if (Source.Value is TDocument document && long.TryParse(step.ToString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var elementId))
        {
            return elements.FindElement(document, elementId) is not { } element ? null : new DecomposedMember
            {
                Name = step.ToString(),
                Depth = 0,
                DeclaringTypeName = typeof(TDocument).Name,
                DeclaringTypeFullName = typeof(TDocument).ToString(),
                State = MemberState.Evaluated,
                Value = composer.ReadValue(element, document)
            };
        }

        var member = _members.Find(step.ToString());

        if (member is { State: MemberState.Pending, IsUnsupported: false })
        {
            composer.Evaluate(member);
        }

        return member;
    }
}
