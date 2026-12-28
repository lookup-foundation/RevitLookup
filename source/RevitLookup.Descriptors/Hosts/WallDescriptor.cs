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

namespace RevitLookup.Descriptors.Hosts;

internal sealed class WallDescriptor(Wall wall) : ElementDescriptor(wall)
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Wall.Dispose)).Disable();
#if REVIT2022_OR_GREATER
        configuration.Member(nameof(Wall.IsWallCrossSectionValid)).Resolve(() => Variants.ForEnum<WallCrossSection, bool>(wall.IsWallCrossSectionValid));
#endif

        configuration.Extension("IsJoinAllowedAtEnd").Register(ResolveIsJoinAllowedAtEnd);
        configuration.Extension("AllowJoinAtEnd").Defer(AllowJoinAtBothEnds);
        configuration.Extension("DisallowJoinAtEnd").Defer(DisallowJoinAtBothEnds);
        return;

        IVariant ResolveIsJoinAllowedAtEnd()
        {
            var isAllowedAtStart = WallUtils.IsWallJoinAllowedAtEnd(wall, 0);
            var isAllowedAtEnd = WallUtils.IsWallJoinAllowedAtEnd(wall, 1);

            return Variants.Values<bool>(2)
                .Add(isAllowedAtStart, $"Start: {isAllowedAtStart}")
                .Add(isAllowedAtEnd, $"End: {isAllowedAtEnd}");
        }

        void AllowJoinAtBothEnds()
        {
            WallUtils.AllowWallJoinAtEnd(wall, 0);
            WallUtils.AllowWallJoinAtEnd(wall, 1);
        }

        void DisallowJoinAtBothEnds()
        {
            WallUtils.DisallowWallJoinAtEnd(wall, 0);
            WallUtils.DisallowWallJoinAtEnd(wall, 1);
        }
    }
}
