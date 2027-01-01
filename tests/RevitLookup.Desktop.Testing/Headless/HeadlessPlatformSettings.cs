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

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Avalonia;
using Avalonia.Platform;

namespace RevitLookup.Desktop.Testing.Headless;

/// <summary>
///     Represents the settings of the headless platform with an unlimited time between the two presses of a double click.
/// </summary>
/// <remarks>
///     Avalonia measures this time with the clock of the computer and accepts at most 500 ms.
///     The first press can take longer on a computer with other running programs.
/// </remarks>
[SuppressMessage("ReSharper", "ClassCanBeSealed.Global", Justification = "DispatchProxy creates a class derived from this one.")]
internal class HeadlessPlatformSettings : DispatchProxy
{
    private IPlatformSettings _settings = null!;

    /// <summary>
    ///     Replaces the settings of the current application.
    /// </summary>
    public static void Use()
    {
        // The reference assembly of Avalonia doesn't declare the members of the locator
        dynamic locator = typeof(AvaloniaLocator).GetProperty("CurrentMutable")!.GetValue(null)!;
        var settings = Create(typeof(IPlatformSettings), typeof(HeadlessPlatformSettings));
        ((HeadlessPlatformSettings)settings)._settings = (IPlatformSettings)locator.GetService(typeof(IPlatformSettings));

        locator.Bind<IPlatformSettings>().ToConstant((IPlatformSettings)settings);
    }

    /// <inheritdoc />
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        return targetMethod!.Name is nameof(IPlatformSettings.GetDoubleTapTime) ? TimeSpan.MaxValue : targetMethod.Invoke(_settings, BindingFlags.DoNotWrapExceptions, binder: null, args, culture: null);
    }
}
