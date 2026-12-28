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

using RevitLookup.Descriptors.Elements;
using RevitLookup.Descriptors.Previews;

namespace RevitLookup.Descriptors.Views;

internal sealed class ViewSheetDescriptor(ViewSheet sheet) : ElementDescriptor(sheet)
{
    /// <inheritdoc />
    /// <remarks>A placeholder is a row of a schedule without a sheet.</remarks>
    public override PreviewSource? GetPreviewSource()
    {
        return sheet.IsPlaceholder ? null : new SheetSource(sheet);
    }

    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(ViewSheet.Dispose)).Disable();
    }
}
