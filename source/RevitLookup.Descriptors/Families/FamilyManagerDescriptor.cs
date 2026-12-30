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

namespace RevitLookup.Descriptors.Families;

internal sealed class FamilyManagerDescriptor(FamilyManager familyManager) : Descriptor, IDescriptorConfigurator, IDescriptorConfigurator<Document>
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(FamilyManager.Dispose)).Disable();
        configuration.Member(nameof(FamilyManager.IsParameterLockable)).Resolve(() => ForParameters(familyManager.IsParameterLockable));
        configuration.Member(nameof(FamilyManager.IsParameterLocked)).Resolve(() => ForParameters(familyManager.IsParameterLocked));
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator<Document> configuration)
    {
        configuration.Member(nameof(FamilyManager.GetAssociatedFamilyParameter)).Resolve(ResolveGetAssociatedFamilyParameter);
        return;

        IVariant ResolveGetAssociatedFamilyParameter(Document context)
        {
            var elementTypes = new FilteredElementCollector(context).WhereElementIsElementType();
            var elements = new FilteredElementCollector(context).WhereElementIsNotElementType().UnionWith(elementTypes).ToElements();
            var associations = new List<(string Name, FamilyParameter FamilyParameter)>();

            foreach (var element in elements)
            {
                string? title = null;

                foreach (Parameter parameter in element.Parameters)
                {
                    if (familyManager.GetAssociatedFamilyParameter(parameter) is { } familyParameter)
                    {
                        title ??= ElementDescriptor.GetTitle(element);
                        associations.Add(($"{title}, {parameter.Definition.Name}", familyParameter));
                    }
                }
            }

            return Variants.ForEach(associations, static association => association.Name, static association => association.FamilyParameter);
        }
    }

    private IVariant ForParameters<TResult>(Func<FamilyParameter, TResult> resolve)
    {
        var parameters = familyManager.Parameters.Cast<FamilyParameter>().ToArray();
        return Variants.ForEach(parameters, static parameter => parameter.Definition.Name, resolve);
    }
}
