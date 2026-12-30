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

using RevitLookup.Descriptors.Elements;

namespace RevitLookup.Descriptors.Views;

internal sealed class IndependentTagDescriptor(IndependentTag tag) : ElementDescriptor(tag)
{
#if REVIT2022_OR_GREATER
    private (Reference Reference, string Title)[] TaggedReferences => field ??= tag.GetTaggedReferences().Select(reference => (reference, GetTitle(reference))).ToArray();

#endif
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(IndependentTag.Dispose)).Disable();
        configuration.Member(nameof(IndependentTag.CanLeaderEndConditionBeAssigned)).Resolve(() => Variants.ForEnum<LeaderEndCondition, bool>(tag.CanLeaderEndConditionBeAssigned));
#if REVIT2022_OR_GREATER
        configuration.Member(nameof(IndependentTag.GetLeaderElbow)).Resolve(() => ForReferences(GetVisibleReferences().Where(item => tag.HasLeaderElbow(item.Reference)), tag.GetLeaderElbow));
        configuration.Member(nameof(IndependentTag.GetLeaderEnd)).Resolve(() => ForReferences(GetVisibleReferences(), tag.GetLeaderEnd));
        configuration.Member(nameof(IndependentTag.HasLeaderElbow)).Resolve(() => ForReferences(GetVisibleReferences(), tag.HasLeaderElbow));
#endif
#if REVIT2023_OR_GREATER
        configuration.Member(nameof(IndependentTag.IsLeaderVisible)).Resolve(() => ForReferences(TaggedReferences, tag.IsLeaderVisible));
#endif
    }
#if REVIT2022_OR_GREATER

    /// <summary>
    ///     Returns the tagged references that have a visible leader.
    /// </summary>
    /// <remarks>Revit 2022 has no method that checks the visibility of a leader.</remarks>
    private IEnumerable<(Reference Reference, string Title)> GetVisibleReferences()
    {
#if REVIT2023_OR_GREATER
        return TaggedReferences.Where(item => tag.IsLeaderVisible(item.Reference));
#else
        return TaggedReferences;
#endif
    }

    /// <summary>
    ///     Returns the title of a tagged element. The element can be in a linked document.
    /// </summary>
    private string GetTitle(Reference reference)
    {
        if (reference.LinkedElementId == ElementId.InvalidElementId)
        {
            return GetTitle(tag.Document, reference.ElementId);
        }

        var linkedDocument = (tag.Document.GetElement(reference.ElementId) as RevitLinkInstance)?.GetLinkDocument();
        return linkedDocument is null ? $"ID{reference.LinkedElementId}" : GetTitle(linkedDocument, reference.LinkedElementId);
    }

    private static IVariant ForReferences<TResult>(IEnumerable<(Reference Reference, string Title)> references, Func<Reference, TResult> resolve)
    {
        return Variants.ForEach(references.ToArray(), static item => item.Title, item => resolve(item.Reference));
    }
#endif
}
