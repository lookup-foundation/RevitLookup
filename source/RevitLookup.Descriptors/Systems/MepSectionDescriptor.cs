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

using Autodesk.Revit.DB.Mechanical;
using RevitLookup.Descriptors.Elements;

namespace RevitLookup.Descriptors.Systems;

internal sealed class MepSectionDescriptor(MEPSection mepSection) : Descriptor, IDescriptorConfigurator, IDescriptorConfigurator<Document>
{
    private (ElementId Id, string Title)[]? _elements;

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(MEPSection.Dispose)).Disable();
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator<Document> configuration)
    {
        configuration.Member(nameof(MEPSection.GetCoefficient)).Resolve(context => ForElements(context, mepSection.GetCoefficient));
        configuration.Member(nameof(MEPSection.GetPressureDrop)).Resolve(context => ForElements(context, mepSection.GetPressureDrop));
        configuration.Member(nameof(MEPSection.GetSegmentLength)).Resolve(context => ForElements(context, mepSection.GetSegmentLength));
        configuration.Member(nameof(MEPSection.IsMain)).Resolve(context => ForElements(context, mepSection.IsMain));
    }

    private IVariant ForElements<TResult>(Document document, Func<ElementId, TResult> resolve)
    {
        _elements ??= mepSection.GetElementIds().Select(elementId => (elementId, ElementDescriptor.GetTitle(document, elementId))).ToArray();
        return Variants.ForEach(_elements, static element => element.Title, element => resolve(element.Id));
    }
}
