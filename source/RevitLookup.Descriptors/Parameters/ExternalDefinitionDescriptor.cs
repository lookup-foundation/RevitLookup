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

using Autodesk.Revit.DB.Structure;

namespace RevitLookup.Descriptors.Parameters;

internal sealed class ExternalDefinitionDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorConfigurator<Document>
{
    private readonly ExternalDefinition _externalDefinition;

    public ExternalDefinitionDescriptor(ExternalDefinition externalDefinition)
    {
        _externalDefinition = externalDefinition;
        Name = externalDefinition.Name;
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Extension(nameof(RebarShapeParameters.IsValidExternalDefinition)).Register(() => RebarShapeParameters.IsValidExternalDefinition(_externalDefinition));
        configuration.Extension("SearchExternalDefinition").Map(nameof(RebarShapeParameters.GetExternalDefinitionForElementId)).NotSupported();

        // Revit adds the parameter to the document if the document doesn't contain it
        configuration.Extension("GetOrCreateRebarShapeParameterElementId").Map(nameof(RebarShapeParameters.GetOrCreateElementIdForExternalDefinition)).Disable();
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator<Document> configuration)
    {
        configuration.Extension("GetRebarShapeParameterElementId").Register(context => RebarShapeParameters.GetElementIdForExternalDefinition(context, _externalDefinition));
    }
}
