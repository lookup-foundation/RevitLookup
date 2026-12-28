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
            var variants = Variants.Values<KeyValuePair<Parameter, FamilyParameter>>(elements.Count);

            foreach (var element in elements)
            {
                foreach (Parameter parameter in element.Parameters)
                {
                    if (familyManager.GetAssociatedFamilyParameter(parameter) is { } familyParameter)
                    {
                        variants.Add(new KeyValuePair<Parameter, FamilyParameter>(parameter, familyParameter));
                    }
                }
            }

            return variants;
        }
    }

    private IVariant ForParameters<TResult>(Func<FamilyParameter, TResult> resolve)
    {
        var parameters = familyManager.Parameters.Cast<FamilyParameter>().ToArray();
        return Variants.ForEach(parameters, static parameter => parameter.Definition.Name, resolve);
    }
}
