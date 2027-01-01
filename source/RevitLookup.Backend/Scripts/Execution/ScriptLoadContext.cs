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

#if NET
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;

namespace RevitLookup.Backend.Scripts.Execution;

/// <summary>
///     Represents the load context of one run of a script, which contains the script and the assemblies of its packages.
/// </summary>
/// <remarks>The context reads the managed assemblies into memory, therefore the client can delete their files.</remarks>
[RequiresUnreferencedCode("A script can use every type of the process.")]
internal sealed class ScriptLoadContext : AssemblyLoadContext, IServiceProvider
{
    /// <summary>
    ///     The runtime assemblies that the context loads a second time.
    /// </summary>
    /// <remarks>
    ///     <para>A separate <c>System.Console</c> separates the output of the script from the output of the other add-ins. <c>netstandard</c> and <c>mscorlib</c> forward the calls of the packages to it.</para>
    ///     <para>The serializer of <c>System.Text.Json</c> stores the types of the script in a static cache and prevents the unload of the context. <c>System.Net.Http.Json</c> has the types of the serializer in its methods.</para>
    /// </remarks>
    private static readonly HashSet<string> SeparateAssemblyNames = ["System.Console", "netstandard", "mscorlib", "System.Text.Json", "System.Net.Http.Json"];

    private readonly string _assemblyPath;
    private readonly AssemblyDependencyResolver _resolver;
    private readonly IReadOnlyList<Assembly> _sharedAssemblies;

    private Action<object?, string[]> _print;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ScriptLoadContext" /> class.
    /// </summary>
    /// <param name="assemblyPath">The path of the compiled script.</param>
    /// <param name="sharedAssemblies">The assemblies whose types the script and the process have in common.</param>
    /// <param name="print">The method that prints an object for <c>Dump</c>.</param>
    public ScriptLoadContext(string assemblyPath, IReadOnlyList<Assembly> sharedAssemblies, Action<object?, string[]> print) : base(Path.GetFileNameWithoutExtension(assemblyPath), isCollectible: true)
    {
        _assemblyPath = assemblyPath;
        _sharedAssemblies = sharedAssemblies;
        _resolver = new AssemblyDependencyResolver(assemblyPath);
        _print = print;

        // The runtime has a strong reference to the context until the unload, and the method can refer to the types of the script
        Unloading += _ => _print = static (_, _) => { };
    }

    /// <summary>
    ///     Loads the compiled script.
    /// </summary>
    /// <returns>The assembly with the entry point.</returns>
    public Assembly LoadScript()
    {
        return LoadFile(_assemblyPath);
    }

    /// <inheritdoc />
    /// <remarks>The source of <c>Dump</c> requests the method, because the script doesn't reference the contracts.</remarks>
    public object? GetService(Type serviceType)
    {
        return serviceType.IsInstanceOfType(_print) ? _print : null;
    }

    /// <inheritdoc />
    protected override Assembly? Load(AssemblyName assemblyName)
    {
        if (_sharedAssemblies.FirstOrDefault(assembly => assembly.GetName().Name == assemblyName.Name) is { } sharedAssembly)
        {
            return sharedAssembly;
        }

        if (_resolver.ResolveAssemblyToPath(assemblyName) is { } path)
        {
            return LoadFile(path);
        }

        return SeparateAssemblyNames.Contains(assemblyName.Name!) ? LoadFromAssemblyPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), $"{assemblyName.Name}.dll")) : null;
    }

    /// <inheritdoc />
    protected override nint LoadUnmanagedDll(string unmanagedDllName)
    {
        return _resolver.ResolveUnmanagedDllToPath(unmanagedDllName) is { } path ? LoadUnmanagedDllFromPath(path) : 0;
    }

    private Assembly LoadFile(string path)
    {
        using var assembly = new MemoryStream(File.ReadAllBytes(path));
        var symbolsPath = Path.ChangeExtension(path, ".pdb");
        using var symbols = File.Exists(symbolsPath) ? new MemoryStream(File.ReadAllBytes(symbolsPath)) : null;

        return LoadFromStream(assembly, symbols);
    }
}
#endif
