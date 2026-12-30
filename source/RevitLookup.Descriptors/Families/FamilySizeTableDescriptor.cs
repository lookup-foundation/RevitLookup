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

internal sealed class FamilySizeTableDescriptor(FamilySizeTable table) : Descriptor, IDescriptorConfigurator
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(FamilySizeTable.Dispose)).Disable();
        configuration.Member(nameof(FamilySizeTable.GetColumnHeader)).Resolve(() => ForColumns(table.GetColumnHeader));
        configuration.Member(nameof(FamilySizeTable.IsValidColumnIndex)).Resolve(() => ForColumns(table.IsValidColumnIndex));
    }

    private IVariant ForColumns<TResult>(Func<int, TResult> resolve)
    {
        return Variants.ForEach(Enumerable.Range(0, table.NumberOfColumns).ToArray(), column => table.GetColumnHeader(column).Name, resolve);
    }
}
