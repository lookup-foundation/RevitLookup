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

using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;

namespace RevitLookup.Descriptors.Sample;

/// <summary>
///     Names a wall by its type and adds the length of its location line to the members that the package describes.
/// </summary>
internal sealed class SampleWallDescriptor : Descriptor, IDescriptorConfigurator
{
    private readonly Wall _wall;

    public SampleWallDescriptor(Wall wall)
    {
        _wall = wall;
        Name = $"{wall.WallType.FamilyName}: {wall.WallType.Name}";
    }

    public void Configure(IMemberConfigurator configuration)
    {
        if (RevitDescriptors.Default.GetDescriptor(_wall, typeof(Wall)) is IDescriptorConfigurator packageDescriptor)
        {
            packageDescriptor.Configure(configuration);
        }

        configuration.Extension("LocationLength").Register(() => (_wall.Location as LocationCurve)?.Curve.Length);
    }
}
