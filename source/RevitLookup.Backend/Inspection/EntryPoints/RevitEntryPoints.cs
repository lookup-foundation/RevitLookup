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

using System.Collections;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Contracts.Inspection;

namespace RevitLookup.Backend.Inspection.EntryPoints;

/// <summary>
///     Represents the objects that the Revit API starts from.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="registries">The objects of the application and the registered objects.</param>
/// <param name="revitObjects">The finder of the parts of the ribbon.</param>
internal sealed class RevitEntryPoints<TDocument>(IRevitRegistries registries, IRevitObjects<TDocument> revitObjects) : IRevitEntryPoints where TDocument : class
{
    /// <summary>
    ///     The first step of a path to the application.
    /// </summary>
    public const string ApplicationStart = "Application";

    private const string RootStart = "Revit";
    private const string UIApplicationStart = "UIApplication";
    private const string UIControlledApplicationStart = "UIControlledApplication";
    private const string RibbonStart = "Ribbon";
    private const string CommandsStart = "Commands";
    private const string PerformanceAdviserStart = "PerformanceAdviser";
    private const string RulesStart = "Rules";
    private const string UpdatersStart = "Updaters";
    private const string SchemasStart = "Schemas";
    private const string ExternalServicesStart = "Services";

    /// <inheritdoc />
    public EntryPoint Root => new($"{registries.Revit}", RootStart)
    {
        Value = registries.Revit,
        GetChildren = GetObjects
    };

    /// <inheritdoc />
    /// <remarks>The rules of <c>PerformanceAdviser</c> have the separate name <c>Rules</c>.</remarks>
    public object? Find(string pathStart)
    {
        return pathStart switch
        {
            RootStart => registries.Revit,
            ApplicationStart => registries.Application,
            UIApplicationStart => registries.UIApplication,
            UIControlledApplicationStart => registries.UIControlledApplication,
            RibbonStart => registries.Ribbon,
            CommandsStart => registries.Commands,
            PerformanceAdviserStart => registries.PerformanceAdviser,
            RulesStart => registries.Rules,
            UpdatersStart => registries.Updaters,
            SchemasStart => registries.Schemas,
            ExternalServicesStart => registries.ExternalServices,
            _ => null
        };
    }

    /// <inheritdoc />
    public bool IsApplicationObject(object value)
    {
        return registries.IsApplicationObject(value);
    }

    private IReadOnlyList<EntryPoint> GetObjects()
    {
        return
        [
            new EntryPoint("Application", ApplicationStart) { Value = registries.Application },
            new EntryPoint("UIApplication", UIApplicationStart) { Value = registries.UIApplication },
            new EntryPoint("UIControlledApplication", UIControlledApplicationStart) { Value = registries.UIControlledApplication },
            new EntryPoint("UI components", RibbonStart)
            {
                Value = registries.Ribbon,
                Alias = "ComponentManager",
                ChildLabel = "tab",
                GetChildren = () => [..GetRibbonItems(registries.Ribbon, RibbonStart).Select(AddPanels)]
            },
            new EntryPoint("Commands", CommandsStart) { GetChildren = () => CreateItemsWithKeys(CommandsStart, registries.Commands, static (_, key) => key.SeparateWords()) },
            new EntryPoint("Performance adviser", PerformanceAdviserStart)
            {
                Value = registries.PerformanceAdviser,
                Alias = "PerformanceAdviser",
                ChildLabel = "rule",
                ChildPath = RulesStart,
                GetChildren = () => CreateItems(RulesStart, registries.Rules)
            },
            new EntryPoint("Updaters", UpdatersStart) { GetChildren = () => CreateItems(UpdatersStart, registries.Updaters) },
            new EntryPoint("Schemas", SchemasStart) { GetChildren = () => CreateItemsWithKeys(SchemasStart, registries.Schemas, (schema, key) => registries.GetName(schema) ?? key) },
            new EntryPoint("External services", ExternalServicesStart) { GetChildren = () => CreateItems(ExternalServicesStart, registries.ExternalServices) }
        ];
    }

    private EntryPoint AddPanels(EntryPoint tab)
    {
        return tab with { ChildLabel = "panel", GetChildren = () => [..GetRibbonItems(tab.Value!, tab.Path).Select(AddButtons)] };
    }

    private EntryPoint AddButtons(EntryPoint panel)
    {
        return panel with { ChildLabel = "button", GetChildren = () => GetRibbonItems(panel.Value!, panel.Path) };
    }

    private IReadOnlyList<EntryPoint> GetRibbonItems(object part, string path)
    {
        return CreateItems(path, (IEnumerable)revitObjects.GetItemSource(part));
    }

    /// <summary>
    ///     Creates the entry points of the items of a collection.
    /// </summary>
    /// <remarks>The path contains the name of an item. If another item has the same name, the path contains the index.</remarks>
    private IReadOnlyList<EntryPoint> CreateItems(string path, IEnumerable collection)
    {
        object[] items = [..collection.Cast<object>()];
        var names = Array.ConvertAll(items, registries.GetName);
        var steps = new ItemPathSteps(names);

        return
        [
            ..items.Select((item, index) =>
            {
                var words = names[index]?.Split([' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries) ?? [];

                return new EntryPoint(words.Length > 0 ? string.Join(" ", words) : item.GetType().Name, path + steps.Format(index)) { Value = item };
            })
        ];
    }

    /// <summary>
    ///     Creates the entry points of the items that have a key, in the order of their names.
    /// </summary>
    private IReadOnlyList<EntryPoint> CreateItemsWithKeys(string path, IEnumerable collection, Func<object, string, string> getName)
    {
        return
        [
            ..collection.Cast<object>()
                .Select(item =>
                {
                    var key = registries.GetKey(item);

                    return new EntryPoint(getName.Invoke(item, key), path + InspectionPath.FormatKey(key))
                    {
                        Value = item,
                        Alias = key
                    };
                })
                .OrderBy(static item => item.Name, StringComparer.OrdinalIgnoreCase)
        ];
    }
}
