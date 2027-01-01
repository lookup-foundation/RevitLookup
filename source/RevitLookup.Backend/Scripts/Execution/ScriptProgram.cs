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
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Scripts;

namespace RevitLookup.Backend.Scripts.Execution;

/// <summary>
///     Runs a compiled script in this process.
/// </summary>
/// <param name="output">The output of the script.</param>
/// <param name="readObject">The function that reads an object with the members at the paths. It runs on the thread of the script.</param>
/// <param name="sharedAssemblies">The assemblies whose types the script and the process have in common.</param>
[RequiresUnreferencedCode("A script can use every type of the process.")]
[RequiresDynamicCode("The runtime compiles the script.")]
internal sealed class ScriptProgram(ScriptOutputBuffer output, Func<object?, IReadOnlyList<string>, ObjectOutput> readObject, params IReadOnlyList<Assembly> sharedAssemblies)
{
    /// <summary>
    ///     The exit code of a script that failed with an exception.
    /// </summary>
    public const int FailureExitCode = 1;

    /// <summary>
    ///     The C# source that declares <c>Dump</c>.
    /// </summary>
    public const string DumpSource = """
                                       #line hidden
                                       #nullable enable

                                       internal static class ObjectDumpExtensions
                                       {
                                           extension<T>(T value)
                                           {
                                               /// <summary>
                                               ///     Prints the object with the values of its members.
                                               /// </summary>
                                               /// <param name="memberPaths">The paths from the object to the values, for example <c>WallType.Name</c>. Without a path, the output is a table with the first members.</param>
                                               /// <returns>The object.</returns>
                                               internal T Dump(params string[] memberPaths)
                                               {
                                                   var loadContext = (global::System.IServiceProvider)global::System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(typeof(ObjectDumpExtensions).Assembly)!;
                                                   var print = (global::System.Action<object?, string[]>)loadContext.GetService(typeof(global::System.Action<object?, string[]>))!;
                                                   print.Invoke(value, memberPaths);

                                                   return value;
                                               }
                                           }
                                       }
                                       """;

    /// <summary>
    ///     Runs a script on this thread and unloads it.
    /// </summary>
    /// <param name="assemblyPath">The path of the compiled script.</param>
    /// <param name="arguments">The arguments of the script.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to end the script at its next output or its next <see langword="await" />.</param>
    /// <returns>The exit code or the exception of the script.</returns>
    /// <exception cref="OperationCanceledException">The client ended the run.</exception>
    /// <remarks>The runtime releases the memory of the script after a garbage collection.</remarks>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public ExitOutput Run(string assemblyPath, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var scriptThreadId = Environment.CurrentManagedThreadId;
        var context = new ScriptLoadContext(assemblyPath, sharedAssemblies, Print);
        var previousContext = SynchronizationContext.Current;

        try
        {
            var script = context.LoadScript();
            RedirectConsole(context.LoadFromAssemblyName(typeof(Console).Assembly.GetName()), scriptThreadId, cancellationToken);

            return Run(script, [..arguments], cancellationToken);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
            context.Unload();
        }

        void Print(object? value, string[] memberPaths)
        {
            if (Environment.CurrentManagedThreadId != scriptThreadId)
            {
                output.Write($"Dump prints an object only on the thread of the script.{Environment.NewLine}", isError: true);
                return;
            }

            cancellationToken.ThrowIfCancellationRequested();
            var target = readObject.Invoke(value, [..memberPaths.Select(InspectionPath.Normalize)]);
            output.Write(memberPaths.Length == 0 ? target : target with { MemberPaths = memberPaths });
        }
    }

    /// <summary>
    ///     Assigns the output of the script to its console.
    /// </summary>
    /// <remarks>The script has no input.</remarks>
    private void RedirectConsole(Assembly consoleAssembly, int scriptThreadId, CancellationToken cancellationToken)
    {
        var console = consoleAssembly.GetType(typeof(Console).FullName!, throwOnError: true)!;

        console.GetMethod(nameof(Console.SetOut))!.Invoke(null, [new ScriptWriter(output, isError: false, scriptThreadId, cancellationToken)]);
        console.GetMethod(nameof(Console.SetError))!.Invoke(null, [new ScriptWriter(output, isError: true, scriptThreadId, cancellationToken)]);
        console.GetMethod(nameof(Console.SetIn))!.Invoke(null, [TextReader.Null]);
    }

    private static ExitOutput Run(Assembly script, string[] arguments, CancellationToken cancellationToken)
    {
        try
        {
            return new ExitOutput { ExitCode = Invoke(script.EntryPoint!, arguments, cancellationToken), HasUndoneChanges = false };
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            var line = new StackTrace(exception, fNeedFileInfo: true).GetFrames().FirstOrDefault(frame => frame.GetFileLineNumber() > 0 && frame.GetMethod()?.Module.Assembly == script);

            return new ExitOutput
            {
                ExitCode = FailureExitCode,
                Exception = new ScriptExceptionInfo
                {
                    Type = exception.GetType().ToString(),
                    Message = exception.Message,
                    FilePath = line?.GetFileName(),
                    LineNumber = line?.GetFileLineNumber()
                },
                HasUndoneChanges = false
            };
        }
    }

    private static int Invoke(MethodInfo entryPoint, string[] arguments, CancellationToken cancellationToken)
    {
        object?[] parameters = entryPoint.GetParameters().Length == 0 ? [] : [arguments];

        // The synchronization context of Revit blocks a script that waits for a task
        SynchronizationContext.SetSynchronizationContext(null);

        if (FindAsyncMethod(entryPoint) is not { } asyncMethod)
        {
            return entryPoint.Invoke(null, BindingFlags.DoNotWrapExceptions, binder: null, parameters, culture: null) as int? ?? 0;
        }

        var synchronizationContext = new ScriptSynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(synchronizationContext);

        var task = (Task)asyncMethod.Invoke(null, BindingFlags.DoNotWrapExceptions, binder: null, parameters, culture: null)!;
        synchronizationContext.Wait(task, cancellationToken);
        task.GetAwaiter().GetResult();

        return (task as Task<int>)?.Result ?? 0;
    }

    /// <summary>
    ///     Finds the asynchronous method for which the entry point waits.
    /// </summary>
    /// <param name="entryPoint">The entry point, which the compiler generates for an asynchronous program.</param>
    /// <returns>The method, or <see langword="null" /> if the program is synchronous.</returns>
    /// <remarks>The generated entry point <see href="https://github.com/dotnet/roslyn/blob/main/src/Compilers/CSharp/Portable/Symbols/Synthesized/SynthesizedEntryPointSymbol.cs">blocks its thread</see>, and the script can't return to it.</remarks>
    private static MethodInfo? FindAsyncMethod(MethodInfo entryPoint)
    {
        if (entryPoint.Name is not "<Main>")
        {
            return null;
        }

        var parameterTypes = entryPoint.GetParameters().Select(static parameter => parameter.ParameterType);

        return entryPoint.DeclaringType!
            .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .FirstOrDefault(method => method.Name is "<Main>$" or "Main" && typeof(Task).IsAssignableFrom(method.ReturnType) && method.GetParameters().Select(static parameter => parameter.ParameterType).SequenceEqual(parameterTypes));
    }
}
#endif
