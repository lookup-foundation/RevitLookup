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

using Autodesk.Revit.UI;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Inspection.EntryPoints;
using UIFrameworkServices;

namespace RevitLookup.Descriptors.Commands;

internal sealed class RevitCommandIdDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorAnnotator
{
    private readonly RevitCommandId _commandId;
    private readonly string? _postableName;

    public RevitCommandIdDescriptor(RevitCommandId commandId)
    {
        _commandId = commandId;
        _postableName = PostableCommands.FindName(commandId);
        Name = _postableName is null ? commandId.Name : _postableName.SeparateWords();
    }

    /// <inheritdoc />
    /// <value>The name in <see cref="PostableCommand" />.</value>
    public override IReadOnlyList<string> Aliases => _postableName is null ? [] : [_postableName];

    /// <inheritdoc />
    /// <value>The keyboard shortcuts of the command.</value>
    public string? RowText => KeyboardShortcutService.getShortcutRep(_commandId.Name)?.Replace("#", ", ");

    /// <inheritdoc />
    public string? Summary => null;

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(RevitCommandId.Dispose)).Disable();
    }
}
