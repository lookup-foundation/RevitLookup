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
using System.Reflection.Emit;
using System.Runtime.Loader;
#endif
using RevitLookup.Backend.Modules;

namespace RevitLookup.Backend.Tests.Modules;

internal sealed class ModuleServiceTests
{
    private readonly ModuleService _modules = new();

    [Test]
    public async Task Get_LoadedAssembly_ReturnsItsNameAndPath(CancellationToken cancellationToken)
    {
        // Arrange
        var assembly = typeof(ModuleServiceTests).Assembly;

        // Act
        var result = await _modules.GetAsync(cancellationToken);
        var module = result.Modules.First(module => module.FullName == assembly.FullName);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(module.Name).IsEqualTo("RevitLookup.Backend.Tests");
            await Assert.That(module.Version).IsEqualTo(assembly.GetName().Version!.ToString());
            await Assert.That(module.Path).IsEqualTo(assembly.Location);
        }
    }

    [Test]
    public async Task Get_SeveralAssemblies_ReturnsThemInTheOrderOfLoading(CancellationToken cancellationToken)
    {
        // Act
        var result = await _modules.GetAsync(cancellationToken);
        var names = result.Modules.Select(static module => module.Name).ToList();

        // Assert
        await Assert.That(names.IndexOf(typeof(object).Assembly.GetName().Name!)).IsEqualTo(0);
        await Assert.That(names.IndexOf("RevitLookup.Backend.Tests")).IsLessThan(names.IndexOf("RevitLookup.Backend"));
    }

#if NET
    [Test]
    public async Task Get_AssemblyInSeveralContexts_ReturnsEachCopy(CancellationToken cancellationToken)
    {
        // Arrange
        var path = typeof(ModuleServiceTests).Assembly.Location;
        var namedContext = new AssemblyLoadContext("Office Tools", isCollectible: true);
        var unnamedContext = new AssemblyLoadContext(name: null, isCollectible: true);
        namedContext.LoadFromAssemblyPath(path);
        unnamedContext.LoadFromAssemblyPath(path);

        // Act
        var result = await _modules.GetAsync(cancellationToken);
        var contexts = result.Modules.Where(static module => module.Name == "RevitLookup.Backend.Tests").Select(static module => module.LoadContext).ToArray();

        // Assert
        await Assert.That(contexts).Contains("Default");
        await Assert.That(contexts).Contains("Office Tools");
        await Assert.That(contexts).Contains(static context => context.StartsWith("System.Runtime.Loader.AssemblyLoadContext #", StringComparison.Ordinal));

        namedContext.Unload();
        unnamedContext.Unload();
    }

    [Test]
    public async Task Get_AssemblyFromMemory_HasNoPath(CancellationToken cancellationToken)
    {
        // Arrange
        var generatedAssembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("Generated"), AssemblyBuilderAccess.Run);

        // Act
        var result = await _modules.GetAsync(cancellationToken);
        var module = result.Modules.Single(static module => module.Name == "Generated");

        // Assert
        await Assert.That(module.Path).IsNull();
        GC.KeepAlive(generatedAssembly);
    }
#endif
}
