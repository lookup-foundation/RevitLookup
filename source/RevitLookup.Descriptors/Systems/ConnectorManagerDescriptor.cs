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

namespace RevitLookup.Descriptors.Systems;

internal sealed class ConnectorManagerDescriptor(ConnectorManager connectorManager) : Descriptor, IDescriptorConfigurator
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(ConnectorManager.Dispose)).Disable();
        configuration.Member(nameof(ConnectorManager.Lookup)).Resolve(ResolveLookup);
        return;

        IVariant ResolveLookup()
        {
            var connectorIds = connectorManager.Connectors.Cast<Connector>().Select(static connector => connector.Id).ToArray();
            return Variants.ForEach(connectorIds, static connectorId => $"Connector {connectorId}", connectorManager.Lookup);
        }
    }
}
