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
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(IndependentTag.Dispose)).Disable();
        configuration.Member(nameof(IndependentTag.CanLeaderEndConditionBeAssigned)).Resolve(() => Variants.ForEnum<LeaderEndCondition, bool>(tag.CanLeaderEndConditionBeAssigned));
#if REVIT2022_OR_GREATER
        configuration.Member(nameof(IndependentTag.GetLeaderElbow)).Resolve(() => ForReferences(GetVisibleReferences().Where(tag.HasLeaderElbow), tag.GetLeaderElbow));
        configuration.Member(nameof(IndependentTag.GetLeaderEnd)).Resolve(() => ForReferences(GetVisibleReferences(), tag.GetLeaderEnd));
        configuration.Member(nameof(IndependentTag.HasLeaderElbow)).Resolve(() => ForReferences(GetVisibleReferences(), tag.HasLeaderElbow));
#endif
#if REVIT2023_OR_GREATER
        configuration.Member(nameof(IndependentTag.IsLeaderVisible)).Resolve(() => ForReferences(tag.GetTaggedReferences(), tag.IsLeaderVisible));
#endif
    }
#if REVIT2022_OR_GREATER

    /// <summary>
    ///     Returns the tagged references that have a visible leader.
    /// </summary>
    /// <remarks>Revit 2022 has no method that checks the visibility of a leader.</remarks>
    private IEnumerable<Reference> GetVisibleReferences()
    {
#if REVIT2023_OR_GREATER
        return tag.GetTaggedReferences().Where(tag.IsLeaderVisible);
#else
        return tag.GetTaggedReferences();
#endif
    }

    private static IVariant ForReferences<TResult>(IEnumerable<Reference> references, Func<Reference, TResult> resolve)
    {
        return Variants.ForEach(references.ToArray(), static reference => $"ID{reference.ElementId}", resolve);
    }
#endif
}
