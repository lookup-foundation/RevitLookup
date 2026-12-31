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
/// <param name="revitObjects">The finder of the objects of Revit.</param>
/// <param name="elements">The elements of the documents.</param>
/// <param name="composer">The reader of the objects.</param>
/// <param name="members">The members of the object at the start of the path.</param>
/// <param name="steps">The steps from the object.</param>
internal sealed class PathReader<TDocument>(IRevitObjects<TDocument> revitObjects, IRevitElements<TDocument> elements, ObjectComposer<TDocument> composer, MemberList<TDocument> members, IReadOnlyList<PathStep> steps) where TDocument : class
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
    ///     Reads the value of the next step.
    /// </summary>
    /// <returns><see langword="true" /> if the path has a further step; otherwise, <see langword="false" />.</returns>
    /// <remarks>The reader calls neither a deferred member, a disabled member, nor a generic method.</remarks>
    public bool ReadNext()
    {
        if (_position == steps.Count)
        {
            return false;
        }

        var step = steps[_position];

        // The key of a single result selects the result itself
        if (step is ItemStep key && key.IsKey(Member?.Value.Description))
        {
            _position++;

            return _position < steps.Count;
        }

        Owner = Source;
        Member = ReadMember(step);
        StepText = step switch
        {
            MemberStep when Member is not null => Member.PathStep,
            ItemStep item when ItemSteps.Create(Owner.Value) is var itemSteps && itemSteps.FindIndex(item) is { } index => itemSteps.Format(index),
            _ => step.ToString()
        };

        if (Member is not { State: MemberState.Evaluated, Value.RawValue: { } value })
        {
            MissingStep = step;
            _position = steps.Count;

            return false;
        }

        var source = new InspectedSource<TDocument>(value, revitObjects.GetDocument(value) ?? Owner.Document, revitObjects.GetPathStart(value) ?? $"{Owner.Path}{StepText}")
        {
            DeclaredType = Member.MemberInfo?.GetValueType(),
            Description = Member.Value.Description
        };

        _members = new MemberList<TDocument>(composer, source);
        _position++;

        return _position < steps.Count;
    }

    private DecomposedMember? ReadMember(PathStep step)
    {
        if (step is ItemStep)
        {
            return composer.ReadItem(revitObjects.GetItemSource(Source.Value), Source.Document, MemberPath.Parse(step.ToString()));
        }

        // The path of an element in a linked document contains the document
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
