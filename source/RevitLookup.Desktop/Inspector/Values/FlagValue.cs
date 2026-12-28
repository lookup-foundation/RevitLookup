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

using LookupFoundation.UI.Avalonia.Inspection;

namespace RevitLookup.Desktop.Inspector.Values;

/// <summary>
///     Represents a <see cref="bool" />, whose <see langword="false" /> is less visible than its <see langword="true" />.
/// </summary>
/// <param name="Value">The value.</param>
internal sealed record FlagValue(bool Value) : FormattedValue
{
    /// <inheritdoc />
    public override string Text => Value ? "true" : "false";
}
