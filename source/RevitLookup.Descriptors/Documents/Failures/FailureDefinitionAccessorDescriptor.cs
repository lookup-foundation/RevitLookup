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

using InvalidOperationException = Autodesk.Revit.Exceptions.InvalidOperationException;

namespace RevitLookup.Descriptors.Documents.Failures;

internal sealed class FailureDefinitionAccessorDescriptor : Descriptor, IDescriptorConfigurator
{
    private readonly FailureDefinitionAccessor _definitionAccessor;

    public FailureDefinitionAccessorDescriptor(FailureDefinitionAccessor definitionAccessor)
    {
        _definitionAccessor = definitionAccessor;

        try
        {
            Name = $"{definitionAccessor.GetSeverity()}: {definitionAccessor.GetDescriptionText()}";
        }
        catch (InvalidOperationException)
        {
            // Revit returns an accessor without a definition for an unknown failure
        }
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(FailureDefinitionAccessor.Dispose)).Disable();
        configuration.Member(nameof(FailureDefinitionAccessor.IsResolutionApplicable)).Resolve(() => Variants.ForEnum<FailureResolutionType, bool>(_definitionAccessor.IsResolutionApplicable));
    }
}
