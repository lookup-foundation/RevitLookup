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
using System.Runtime.Loader;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.Text;
using RevitLookup.Contracts.Scripts.Execution;

namespace RevitLookup.Contracts.Tests.Scripts;

/// <summary>
///     Represents a script that a test compiled without the .NET SDK.
/// </summary>
internal sealed class CompiledScript : IDisposable
{
    private const string GlobalUsings = "global using System; global using System.Collections.Generic; global using System.IO; global using System.Linq; global using System.Threading; global using System.Threading.Tasks;";

    private static readonly MetadataReference[] References = [..((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(static path => MetadataReference.CreateFromFile(path))];

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("RevitLookup.Tests-");
    private readonly List<WeakReference> _loadContexts = [];

    private CompiledScript(string source)
    {
        AssemblyPath = Path.Combine(_folder.FullName, $"{_folder.Name}.dll");
        SourcePath = Path.Combine(_folder.FullName, $"{_folder.Name}.cs");
        Compile(source);
        AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
    }

    /// <summary>
    ///     Gets the path of the compiled assembly.
    /// </summary>
    public string AssemblyPath { get; }

    /// <summary>
    ///     Gets the path of the source file that the symbols contain.
    /// </summary>
    public string SourcePath { get; }

    /// <summary>
    ///     Compiles a script.
    /// </summary>
    /// <param name="source">The source of the script.</param>
    /// <returns>The script in a temporary folder.</returns>
    public static CompiledScript Create(string source)
    {
        return new CompiledScript(source);
    }

    /// <summary>
    ///     Replaces the assembly.
    /// </summary>
    /// <param name="source">The source of the changed script.</param>
    public void Compile(string source)
    {
        var options = new CSharpParseOptions(LanguageVersion.Latest);
        var compilation = CSharpCompilation.Create(_folder.Name,
            [
                CSharpSyntaxTree.ParseText(SourceText.From(source, Encoding.UTF8), options, SourcePath),
                CSharpSyntaxTree.ParseText(SourceText.From(ScriptProgram.DumpSource, Encoding.UTF8), options, "Dump.cs"),
                CSharpSyntaxTree.ParseText(SourceText.From(GlobalUsings, Encoding.UTF8), options, "GlobalUsings.cs")
            ],
            References,
            new CSharpCompilationOptions(OutputKind.ConsoleApplication, nullableContextOptions: NullableContextOptions.Enable));

        using var assembly = File.Create(AssemblyPath);
        using var symbols = File.Create(Path.ChangeExtension(AssemblyPath, ".pdb"));
        var result = compilation.Emit(assembly, symbols, options: new EmitOptions(debugInformationFormat: DebugInformationFormat.PortablePdb));

        if (!result.Success)
        {
            throw new ArgumentException(string.Join(Environment.NewLine, result.Diagnostics), nameof(source));
        }
    }

    /// <summary>
    ///     Collects the memory until the runtime unloads the contexts of the ended runs.
    /// </summary>
    /// <returns><see langword="true" /> if the script ran and each context is unloaded; otherwise, <see langword="false" />.</returns>
    /// <remarks>The number of the collections is from <see href="https://learn.microsoft.com/dotnet/standard/assembly/unloadability#use-a-custom-collectible-assemblyloadcontext">the example of .NET</see>.</remarks>
    public bool WaitForUnload()
    {
        for (var i = 0; _loadContexts.Exists(static loadContext => loadContext.IsAlive) && i < 10; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        return _loadContexts.Count > 0 && _loadContexts.TrueForAll(static loadContext => !loadContext.IsAlive);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
        _folder.Delete(recursive: true);
    }

    private void OnAssemblyLoad(object? sender, AssemblyLoadEventArgs eventArgs)
    {
        if (eventArgs.LoadedAssembly.GetName().Name == _folder.Name)
        {
            _loadContexts.Add(new WeakReference(AssemblyLoadContext.GetLoadContext(eventArgs.LoadedAssembly)));
        }
    }
}
#endif
