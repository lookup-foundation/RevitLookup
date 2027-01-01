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

namespace RevitLookup.Descriptors.Documents.Worksharing;

internal sealed class WorksetTableDescriptor(WorksetTable worksetTable) : Descriptor, IDescriptorConfigurator, IDescriptorConfigurator<Document>
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(WorksetTable.Dispose)).Disable();
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator<Document> configuration)
    {
        configuration.Member(nameof(WorksetTable.GetWorkset))
            .When(static parameters => parameters.Length == 1 && parameters[0].ParameterType == typeof(WorksetId))
            .Resolve(ResolveGetWorkset);

        return;

        IVariant ResolveGetWorkset(Document context)
        {
            var worksets = new FilteredWorksetCollector(context).ToArray();
            return Variants.ForEach(worksets, static workset => workset.Name, workset => worksetTable.GetWorkset(workset.Id));
        }
    }
}
