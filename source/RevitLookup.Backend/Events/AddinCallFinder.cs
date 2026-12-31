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

using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RevitLookup.Backend.Events;

/// <summary>
///     Finds the method of an add-in that called Revit.
/// </summary>
/// <param name="apiAssembly">The assembly of the Revit API. An add-in references it and has another folder.</param>
internal sealed class AddinCallFinder(Assembly apiAssembly) : IEventCallerFinder
{
    // The table doesn't prevent the unload of a script
    private readonly ConditionalWeakTable<Assembly, StrongBox<bool>> _addins = new();
    private readonly string? _apiName = apiAssembly.GetName().Name;
    private readonly string? _revitDirectory = Path.GetDirectoryName(apiAssembly.Location);

    /// <summary>
    ///     Finds the last method of an add-in in the call stack of the current thread.
    /// </summary>
    /// <returns>The full name of the method, or <see langword="null" /> if the call stack contains none.</returns>
    /// <remarks>The method skips its own callers, which are the handler of the event.</remarks>
    /// <example>In the handler of <c>DocumentChanged</c>, the method is the one that called <c>Transaction.Commit</c>.</example>
    public string? FindCaller()
    {
        var methods = new StackTrace(fNeedFileInfo: false)
            .GetFrames()
            .Select(static frame => frame?.GetMethod())
            .SkipWhile(static method => method?.Module.Assembly == typeof(AddinCallFinder).Assembly);

        foreach (var method in methods)
        {
            if (method?.DeclaringType is { } type && _addins.GetValue(type.Assembly, assembly => new StrongBox<bool>(IsAddin(assembly))).Value)
            {
                return GetName(method, type);
            }
        }

        return null;
    }

    private bool IsAddin(Assembly assembly)
    {
        return Array.Exists(assembly.GetReferencedAssemblies(), reference => reference.Name == _apiName)
            && !string.Equals(Path.GetDirectoryName(assembly.IsDynamic ? string.Empty : assembly.Location), _revitDirectory, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Returns the name of a method in its source code.
    /// </summary>
    /// <remarks>The compiler moves the body of an asynchronous or anonymous method to a generated type or method. Its name has the name of the source method in angle brackets.</remarks>
    private static string GetName(MethodBase method, Type type)
    {
        var name = GetSourceName(method.Name) ?? method.Name;

        while (type.DeclaringType is { } declaringType && type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false))
        {
            name = GetSourceName(type.Name) ?? name;
            type = declaringType;
        }

        return $"{(type.FullName ?? type.Name).Replace('+', '.')}.{name}";
    }

    private static string? GetSourceName(string generatedName)
    {
        var start = generatedName.LastIndexOf('<') + 1;
        var end = generatedName.IndexOf('>', start);

        return end > start && start > 0 ? generatedName[start..end] : null;
    }
}
