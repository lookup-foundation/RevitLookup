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

#if REVIT2022_OR_GREATER
namespace RevitLookup.Descriptors.Elements;

internal sealed class RevisionNumberingSequenceDescriptor(RevisionNumberingSequence sequence) : ElementDescriptor(sequence)
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(RevisionNumberingSequence.Dispose)).Disable();
        configuration.Member(nameof(RevisionNumberingSequence.GetAllRevisionNumberingSequences)).Resolve(ResolveGetAllRevisionNumberingSequences);
        return;

        IVariant ResolveGetAllRevisionNumberingSequences()
        {
            var sequenceIds = RevisionNumberingSequence.GetAllRevisionNumberingSequences(sequence.Document);
            var variants = Variants.Values<ElementId>(sequenceIds.Count);
            foreach (var sequenceId in sequenceIds)
            {
                variants.Add(sequenceId);
            }

            return variants;
        }
    }
}
#endif
