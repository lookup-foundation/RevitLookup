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

namespace RevitLookup.Descriptors.ApplicationServices;

internal sealed class UpdaterInfoDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorAnnotator
{
    private readonly UpdaterInfo _info;

    public UpdaterInfoDescriptor(UpdaterInfo info)
    {
        _info = info;
        Name = info.UpdaterName;
    }

    /// <inheritdoc />
    /// <value>The name of the application that registered the updater.</value>
    public string RowText => _info.ApplicationName;

    /// <inheritdoc />
    public string Summary => _info.AdditionalInformation;

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(UpdaterInfo.Dispose)).Disable();
    }
}
