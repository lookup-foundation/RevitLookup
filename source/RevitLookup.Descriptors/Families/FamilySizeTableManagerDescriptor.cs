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

internal sealed class FamilySizeTableManagerDescriptor(FamilySizeTableManager manager) : Descriptor, IDescriptorConfigurator
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(FamilySizeTableManager.Dispose)).Disable();
        configuration.Member(nameof(FamilySizeTableManager.GetFamilySizeTableManager)).Resolve(() => manager);
        configuration.Member(nameof(FamilySizeTableManager.GetSizeTable)).Resolve(() => ForSizeTables(manager.GetSizeTable));
        configuration.Member(nameof(FamilySizeTableManager.HasSizeTable)).Resolve(() => ForSizeTables(manager.HasSizeTable));
    }

    private IVariant ForSizeTables<TResult>(Func<string, TResult> resolve)
    {
        return Variants.ForEach(manager.GetAllSizeTableNames().ToArray(), static name => name, resolve);
    }
}
