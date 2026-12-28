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

using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit;
using RevitLookup.Descriptors.Actions;

namespace RevitLookup.Descriptors.Commands;

/// <summary>
///     Puts a command of Revit into its queue. Revit starts the command when it's idle.
/// </summary>
internal sealed class RunInRevitAction : DescriptorAction<RevitCommandId, Document>
{
    /// <inheritdoc />
    public override string Id => "runInRevit";

    /// <inheritdoc />
    public override string Name => "Run in Revit";

    /// <inheritdoc />
    protected override bool CanExecute(RevitCommandId commandId, Document? document)
    {
        return RevitContext.UiApplication.CanPostCommand(commandId);
    }

    /// <inheritdoc />
    protected override IReadOnlyList<object> Execute(RevitCommandId commandId, Document? document)
    {
        RevitContext.UiApplication.PostCommand(commandId);
        return [];
    }
}
