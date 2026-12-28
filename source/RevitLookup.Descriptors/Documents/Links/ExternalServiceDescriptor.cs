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

using Autodesk.Revit.DB.ExternalService;

namespace RevitLookup.Descriptors.Documents.Links;

internal sealed class ExternalServiceDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorAnnotator
{
    private readonly ExternalService _service;

    public ExternalServiceDescriptor(ExternalService service)
    {
        _service = service;
        Name = service.Name;
    }

    /// <inheritdoc />
    public override IReadOnlyList<string> Aliases => [_service.ServiceId.Guid.ToString()];

    /// <inheritdoc />
    /// <value>The number of the registered servers.</value>
    public string RowText => _service.NumberOfServers == 1 ? "1 server" : $"{_service.NumberOfServers} servers";

    /// <inheritdoc />
    public string Summary => _service.Description;

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(ExternalService.Dispose)).Disable();
        configuration.Member(nameof(ExternalService.GetServer)).Resolve(ResolveGetServer);
        return;

        IVariant ResolveGetServer()
        {
            var serverIds = _service.GetRegisteredServerIds();
            var variants = Variants.Values<IExternalServer>(serverIds.Count);
            foreach (var serverId in serverIds)
            {
                variants.Add(_service.GetServer(serverId));
            }

            return variants;
        }
    }
}
