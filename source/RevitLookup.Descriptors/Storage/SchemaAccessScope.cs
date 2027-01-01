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

using System.ComponentModel;
using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.System.Memory;

namespace RevitLookup.Descriptors.Storage;

/// <summary>
///     Represents a scope in which Revit reads every schema of the extensible storage.
/// </summary>
/// <remarks>
///     Revit compares the read access level of a schema with the add-in that reads the schema.
///     The scope replaces the pointer to this check for the whole process until <see cref="Dispose" />.
///     Only the Revit thread opens a scope.
/// </remarks>
internal sealed class SchemaAccessScope : IDisposable
{
    /// <summary>
    ///     The library of Revit that checks the access.
    /// </summary>
    private const string ModuleName = "Utility.dll";

    /// <summary>
    ///     The exported name of the variable <c>s_checkAccess</c>, a pointer to the function that checks the access.
    /// </summary>
    private const string ExportSymbol = "?s_checkAccess@@3P6A_NW4Enum@ESAccessLevel@@AEBVAString@@AEBVGUIDvalue@@@ZEA";

    private readonly nint _address;
    private readonly nint _original;
    private bool _isDisposed;

    private SchemaAccessScope(nint address, nint original)
    {
        _address = address;
        _original = original;
    }

    /// <summary>
    ///     Opens a scope.
    /// </summary>
    /// <returns>A <see cref="SchemaAccessScope" />. The caller disposes the scope after the read.</returns>
    /// <exception cref="InvalidOperationException">The library of Revit exports no check, or Windows rejects the access to the memory.</exception>
    public static SchemaAccessScope Open()
    {
        var address = FindCheck();
        var original = Marshal.ReadIntPtr(address);
        Write(address, IntPtr.Zero);

        return new SchemaAccessScope(address, original);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        Write(_address, _original);
    }

    private static nint FindCheck()
    {
        using var module = DescriptorMethods.GetModuleHandle(ModuleName);
        if (!module.IsInvalid && DescriptorMethods.GetProcAddress(module, ExportSymbol) is { IsNull: false } address)
        {
            return address;
        }

        throw new InvalidOperationException($"RevitLookup reads the schemas with restricted access only if the library '{ModuleName}' of Revit exports '{ExportSymbol}'.");
    }

    private static unsafe void Write(nint address, nint value)
    {
        if (!DescriptorMethods.VirtualProtect((void*)address, (nuint)IntPtr.Size, PAGE_PROTECTION_FLAGS.PAGE_READWRITE, out var protection))
        {
            throw new InvalidOperationException("Windows rejected the access to the memory of Revit. RevitLookup requires this access to read the schemas with restricted access.", new Win32Exception(Marshal.GetLastWin32Error()));
        }

        Marshal.WriteIntPtr(address, value);
        DescriptorMethods.VirtualProtect((void*)address, (nuint)IntPtr.Size, protection, out _);
    }
}
