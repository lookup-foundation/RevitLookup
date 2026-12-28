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
using Avalonia.Controls;
using Avalonia.Platform;

namespace RevitLookup.Desktop.Tests.Windows;

/// <summary>
///     Represents a headless platform whose windows draw their own title bar with the window buttons, as Avalonia does on Windows.
/// </summary>
/// <remarks>
///     <para>The proxy forwards each other member to the headless platform and to its windows.</para>
///     <para>The keys and the mouse of the headless tests require a window of the headless platform, and a window of the proxy has only a layout.</para>
/// </remarks>
[SuppressMessage("ReSharper", "ClassCanBeSealed.Global", Justification = "DispatchProxy creates a class derived from this one.")]
internal class DrawnTitleBarPlatform : DispatchProxy
{
    /// <summary>
    ///     The value of <c>PlatformRequestedDrawnDecoration.TitleBar</c>, which the reference assembly of Avalonia doesn't declare.
    /// </summary>
    private const int TitleBarDecoration = 8;

    private Action<bool>? _clientAreaChanged;
    private bool _isClientAreaExtended;
    private object _target = null!;
    private Action<WindowState>? _windowStateChanged;

    /// <summary>
    ///     Replaces the platform for the windows that the current test creates.
    /// </summary>
    /// <remarks>The headless session restores the platform after the test.</remarks>
    public static void Use()
    {
        // The reference assembly of Avalonia doesn't declare the members of the locator
        dynamic locator = typeof(AvaloniaLocator).GetProperty("CurrentMutable")!.GetValue(null)!;
        object platform = locator.GetService(typeof(IWindowingPlatform));

        locator.Bind<IWindowingPlatform>().ToConstant((IWindowingPlatform)CreateProxy(typeof(IWindowingPlatform), platform));
    }

    /// <inheritdoc />
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        switch (targetMethod!.Name)
        {
            case "CreateWindow":
                return CreateProxy(typeof(IWindowImpl), Forward()!);
            case "get_NeedsManagedDecorations":
                return true;
            case "get_RequestedDrawnDecorations":
                return Enum.ToObject(targetMethod.ReturnType, TitleBarDecoration);
            case "get_IsClientAreaExtendedToDecorations":
                return _isClientAreaExtended;
            case "set_ExtendClientAreaToDecorationsChanged":
                _clientAreaChanged = (Action<bool>?)args![0];
                return Forward();
            case "SetExtendClientAreaToDecorationsHint":
                _isClientAreaExtended = (bool)args![0]!;
                _clientAreaChanged?.Invoke(_isClientAreaExtended);
                return null;
            case "set_WindowStateChanged":
                _windowStateChanged = (Action<WindowState>?)args![0];
                return Forward();
            case "set_WindowState":
                Forward();
                _windowStateChanged?.Invoke((WindowState)args![0]!);
                return null;
            default:
                return Forward();
        }

        object? Forward()
        {
            return targetMethod.Invoke(_target, BindingFlags.DoNotWrapExceptions, binder: null, args, culture: null);
        }
    }

    private static object CreateProxy(Type type, object target)
    {
        var proxy = Create(type, typeof(DrawnTitleBarPlatform));
        ((DrawnTitleBarPlatform)proxy)._target = target;

        return proxy;
    }
}
