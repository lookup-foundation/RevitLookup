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

using Autodesk.Revit.Attributes;
using RevitLookup.Contracts.Selection;

namespace RevitLookup.Commands;

/// <summary>
///     Represents the command that opens an element of a link that the person picks.
/// </summary>
[UsedImplicitly]
[Transaction(TransactionMode.Manual)]
public sealed class PickLinkedElementCommand : WindowCommand
{
    /// <inheritdoc />
    public override void Execute()
    {
        _ = Window.PickAsync(PickKind.LinkedElement);
    }
}
