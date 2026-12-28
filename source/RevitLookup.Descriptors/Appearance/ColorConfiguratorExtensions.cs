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

using Color = System.Drawing.Color;

namespace RevitLookup.Descriptors.Appearance;

/// <summary>
///     Contains extension members for <see cref="IMemberConfigurator" />.
/// </summary>
internal static class ColorConfiguratorExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="IMemberConfigurator" />.
    /// </summary>
    /// <param name="configuration">The configurator of the descriptor of a color.</param>
    extension(IMemberConfigurator configuration)
    {
        /// <summary>
        ///     Adds the notations and the name of a color.
        /// </summary>
        /// <param name="getColor">A function that returns the color.</param>
        public void AddColorNotations(Func<Color> getColor)
        {
            configuration.Extension("HEX").Register(() => ColorFormatter.ToHex(getColor()));
            configuration.Extension("HEX int").Register(() => ColorFormatter.ToHexInteger(getColor()));
            configuration.Extension("RGB").Register(() => ColorFormatter.ToRgb(getColor()));
            configuration.Extension("HSL").Register(() => ColorFormatter.ToHsl(getColor()));
            configuration.Extension("HSV").Register(() => ColorFormatter.ToHsv(getColor()));
            configuration.Extension("CMYK").Register(() => ColorFormatter.ToCmyk(getColor()));
            configuration.Extension("HSB").Register(() => ColorFormatter.ToHsb(getColor()));
            configuration.Extension("HSI").Register(() => ColorFormatter.ToHsi(getColor()));
            configuration.Extension("HWB").Register(() => ColorFormatter.ToHwb(getColor()));
            configuration.Extension("NCol").Register(() => ColorFormatter.ToNaturalColor(getColor()));
            configuration.Extension("CIELAB").Register(() => ColorFormatter.ToCieLab(getColor()));
            configuration.Extension("CIEXYZ").Register(() => ColorFormatter.ToCieXyz(getColor()));
            configuration.Extension("VEC4").Register(() => ColorFormatter.ToVector(getColor()));
            configuration.Extension("Decimal").Register(() => ColorFormatter.ToDecimal(getColor()));
            configuration.Extension("Name").Register(() => KnownColors.GetClosestName(getColor()));
        }
    }
}
