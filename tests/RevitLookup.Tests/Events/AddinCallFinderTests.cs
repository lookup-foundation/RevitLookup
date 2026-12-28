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
using RevitLookup.Contracts.Events;
using RevitLookup.Events;

namespace RevitLookup.Tests.Events;

internal sealed class AddinCallFinderTests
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

    [Test]
    [Arguments("Execute", "DoorTools.RenumberCommand.Execute")]
    [Arguments("ExecuteAsync", "DoorTools.RenumberCommand.CommitAsync")]
    [Arguments("ExecuteAnonymous", "DoorTools.RenumberCommand.ExecuteAnonymous")]
    public async Task FindCaller_CommitOfAddin_ReturnsItsMethod(string methodName, string expectedCaller)
    {
        // Arrange
        var finder = new AddinCallFinder(typeof(RecordedEvent).Assembly);
        var command = CommandType.GetMethod(methodName)!.CreateDelegate<Action<Action>>();
        string? caller = null;

        // Act
        command.Invoke(() => caller = finder.FindCaller());

        // Assert
        await Assert.That(caller).IsEqualTo(expectedCaller);
    }

    [Test]
    public async Task FindCaller_CallOfRevit_ReturnsNull()
    {
        // Arrange
        var finder = new AddinCallFinder(typeof(RecordedEvent).Assembly);

        // Act
        var caller = finder.FindCaller();

        // Assert
        await Assert.That(caller).IsNull().Because("the tests are in the folder of the assembly that represents the Revit API");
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
