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

using RevitLookup.Descriptors.Previews;

namespace RevitLookup.Descriptors.Geometry;

internal sealed class BoundingBoxXyzDescriptor(BoundingBoxXYZ box) : Descriptor, IDescriptorConfigurator, IDescriptorPreviewer
{
    /// <inheritdoc />
    public PreviewSource GetPreviewSource()
    {
        return new ShapeSource(box);
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(BoundingBoxXYZ.Dispose)).Disable();
        configuration.Member("Bounds").Resolve(() => Variants.ForEach([0, 1], static bound => $"Bound {bound}", box.get_Bounds));
        configuration.Member("MinEnabled").Resolve(() => ForDimensions(box.get_MinEnabled));
        configuration.Member("MaxEnabled").Resolve(() => ForDimensions(box.get_MaxEnabled));
        configuration.Member("BoundEnabled").Resolve(ResolveBoundEnabled);

        configuration.Extension("Centroid").Register(() => (box.Min + box.Max) / 2);
        configuration.Extension("Vertices").Register(ResolveVertices);
        configuration.Extension("Volume").Register(ResolveVolume);
        configuration.Extension("SurfaceArea").Register(ResolveSurfaceArea);
        return;

        IVariant ResolveBoundEnabled()
        {
            (int Bound, int Dimension)[] pairs = [(0, 0), (0, 1), (0, 2), (1, 0), (1, 1), (1, 2)];
            return Variants.ForEach(pairs, static pair => $"Bound {pair.Bound}, dimension {pair.Dimension}", pair => box.get_BoundEnabled(pair.Bound, pair.Dimension));
        }

        IVariant ResolveVertices()
        {
            return Variants.Values<XYZ>(8)
                .Add(new XYZ(box.Min.X, box.Min.Y, box.Min.Z))
                .Add(new XYZ(box.Min.X, box.Min.Y, box.Max.Z))
                .Add(new XYZ(box.Min.X, box.Max.Y, box.Min.Z))
                .Add(new XYZ(box.Min.X, box.Max.Y, box.Max.Z))
                .Add(new XYZ(box.Max.X, box.Min.Y, box.Min.Z))
                .Add(new XYZ(box.Max.X, box.Min.Y, box.Max.Z))
                .Add(new XYZ(box.Max.X, box.Max.Y, box.Min.Z))
                .Add(new XYZ(box.Max.X, box.Max.Y, box.Max.Z));
        }

        object? ResolveVolume()
        {
            var size = box.Max - box.Min;
            return size.X * size.Y * size.Z;
        }

        object? ResolveSurfaceArea()
        {
            var size = box.Max - box.Min;
            return 2 * (size.X * size.Y + size.X * size.Z + size.Y * size.Z);
        }
    }

    private static IVariant ForDimensions(Func<int, bool> resolve)
    {
        return Variants.ForEach([0, 1, 2], static dimension => $"Dimension {dimension}", resolve);
    }
}
