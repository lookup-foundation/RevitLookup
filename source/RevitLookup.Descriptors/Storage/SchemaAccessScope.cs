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

namespace RevitLookup.Descriptors.Storage;

/// <summary>
///     Represents a scope in which Revit reads every schema of the extensible storage.
/// </summary>
/// <remarks>
///     Revit compares the read access level of a schema with the add-in that reads the schema.
///     The scope replaces the pointer to this check for the whole process until <see cref="Dispose" />.
///     Only the Revit thread opens a scope.
/// </remarks>
#if NET
internal sealed partial class SchemaAccessScope : IDisposable
#else
internal sealed class SchemaAccessScope : IDisposable
#endif
{
    /// <summary>
    ///     The library of Revit that checks the access.
    /// </summary>
    private const string ModuleName = "Utility.dll";

    /// <summary>
    ///     The exported name of the variable <c>s_checkAccess</c>, a pointer to the function that checks the access.
    /// </summary>
    private const string ExportSymbol = "?s_checkAccess@@3P6A_NW4Enum@ESAccessLevel@@AEBVAString@@AEBVGUIDvalue@@@ZEA";

    /// <summary>
    ///     The memory protection constant <see href="https://learn.microsoft.com/windows/win32/memory/memory-protection-constants">PAGE_READWRITE</see>.
    /// </summary>
    private const uint PageReadWrite = 0x04;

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
#if NET
        if (NativeLibrary.TryLoad(ModuleName, out var module) && NativeLibrary.TryGetExport(module, ExportSymbol, out var address))
        {
            return address;
        }
#else
        var module = LoadLibrary(ModuleName);
        if (module != IntPtr.Zero && GetProcAddress(module, ExportSymbol) is var address && address != IntPtr.Zero)
        {
            return address;
        }
#endif

        throw new InvalidOperationException($"RevitLookup reads the schemas with restricted access only if the library '{ModuleName}' of Revit exports '{ExportSymbol}'.");
    }

    private static void Write(nint address, nint value)
    {
        if (!VirtualProtect(address, (nuint)IntPtr.Size, PageReadWrite, out var protection))
        {
            throw new InvalidOperationException("Windows rejected the access to the memory of Revit. RevitLookup requires this access to read the schemas with restricted access.", new Win32Exception(Marshal.GetLastWin32Error()));
        }

        Marshal.WriteIntPtr(address, value);
        VirtualProtect(address, (nuint)IntPtr.Size, protection, out _);
    }

#if NET
    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool VirtualProtect(nint address, nuint size, uint newProtection, out uint oldProtection);
#else
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool VirtualProtect(nint address, nuint size, uint newProtection, out uint oldProtection);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint LoadLibrary(string fileName);

    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
    private static extern nint GetProcAddress(nint module, string name);
#endif
}
