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
using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RevitLookup.Backend.Tests.Events;

/// <summary>
///     Represents an add-in with a command that commits a transaction.
/// </summary>
internal static class SampleAddin
{
    /// <summary>
    ///     The source of an add-in. <c>RevitLookup.Contracts</c> represents the Revit API.
    /// </summary>
    private const string AddinSource =
        """
        using System;
        using System.Threading.Tasks;
        using RevitLookup.Contracts.Events;

        namespace DoorTools;

        public static class RenumberCommand
        {
            public static void Execute(Action commit)
            {
                GC.KeepAlive(typeof(RecordedEvent));
                commit.Invoke();
                GC.KeepAlive(commit);
            }

            public static void ExecuteAsync(Action commit)
            {
                CommitAsync(commit).GetAwaiter().GetResult();
            }

            public static void ExecuteAnonymous(Action commit)
            {
                var call = () =>
                {
                    commit.Invoke();
                    GC.KeepAlive(commit);
                };

                call.Invoke();
                GC.KeepAlive(call);
            }

            private static async Task CommitAsync(Action commit)
            {
                commit.Invoke();
                await Task.CompletedTask;
            }
        }
        """;

    private static readonly Type CommandType = Compile(AddinSource).GetType("DoorTools.RenumberCommand")!;

    /// <summary>
    ///     Runs the command.
    /// </summary>
    /// <param name="methodName">The method of the command that commits the transaction.</param>
    /// <param name="commit">The function that commits the transaction.</param>
    public static void Run(string methodName, Action commit)
    {
        CommandType.GetMethod(methodName)!.CreateDelegate<Action<Action>>().Invoke(commit);
    }

    private static Assembly Compile(string source)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(static path => MetadataReference.CreateFromFile(path));
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, optimizationLevel: OptimizationLevel.Release);
        var compilation = CSharpCompilation.Create("DoorTools", [CSharpSyntaxTree.ParseText(source)], references, options);
        using var assembly = new MemoryStream();
        var result = compilation.Emit(assembly);

        if (!result.Success)
        {
            throw new ArgumentException(string.Join(Environment.NewLine, result.Diagnostics), nameof(source));
        }

        assembly.Position = 0;

        return AssemblyLoadContext.Default.LoadFromStream(assembly);
    }
}
#endif
