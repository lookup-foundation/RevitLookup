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

namespace RevitLookup.Descriptors.Views;

/// <summary>
///     Describes a level or a grid line.
/// </summary>
/// <param name="datumPlane">The level or the grid line.</param>
internal sealed class DatumPlaneDescriptor(DatumPlane datumPlane) : ElementDescriptor(datumPlane)
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(DatumPlane.Dispose)).Disable();
        configuration.Member(nameof(DatumPlane.CanBeVisibleInView)).Resolve(ResolveCanBeVisibleInView);
        return;

        IVariant ResolveCanBeVisibleInView()
        {
            var views = new FilteredElementCollector(datumPlane.Document).WhereElementIsNotElementType().OfClass(typeof(View)).Cast<View>().ToArray();
            return Variants.ForEach(views, GetName, datumPlane.CanBeVisibleInView);
        }
    }
}
