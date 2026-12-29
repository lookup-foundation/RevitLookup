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

using Autodesk.Revit.UI;
using Autodesk.Windows;
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Backend.Inspection.Values;

namespace RevitLookup.Inspection.EntryPoints;

/// <summary>
///     Represents the objects that the API of this Revit starts from.
/// </summary>
/// <param name="revit">The running Revit.</param>
internal sealed class RevitEntryPoints(RunningRevit revit) : IRevitEntryPoints
{
    private const string RootStart = "Revit";
    private const string ApplicationStart = "Application";
    private const string UiApplicationStart = "UIApplication";
    private const string UiControlledApplicationStart = "UIControlledApplication";
    private const string RibbonStart = "Ribbon";
    private const string CommandsStart = "Commands";
    private const string PerformanceAdviserStart = "PerformanceAdviser";
    private const string RulesStart = "Rules";
    private const string UpdatersStart = "Updaters";
    private const string SchemasStart = "Schemas";
    private const string ExternalServicesStart = "Services";

    /// <inheritdoc />
    public EntryPoint Root => new(revit.ToString(), RootStart)
    {
        Value = revit,
        GetChildren = GetObjects
    };

    /// <inheritdoc />
    /// <remarks>The rules of <c>PerformanceAdviser</c> have the separate name <c>Rules</c>.</remarks>
    public object? Find(string pathStart)
    {
        return pathStart switch
        {
            RootStart => revit,
            ApplicationStart => revit.Application,
            UiApplicationStart => revit.UIApplication,
            UiControlledApplicationStart => revit.UIControlledApplication,
            RibbonStart => typeof(ComponentManager),
            CommandsStart => revit.Commands,
            PerformanceAdviserStart => revit.PerformanceAdviser,
            RulesStart => revit.PerformanceAdviser.GetAllRuleIds(),
            UpdatersStart => revit.Updaters,
            SchemasStart => revit.Schemas,
            ExternalServicesStart => revit.ExternalServices,
            _ => null
        };
    }

    /// <inheritdoc />
    public bool IsApplicationObject(object value)
    {
        return ApplicationObjects.Contains(value);
    }

    private IReadOnlyList<EntryPoint> GetObjects()
    {
        return
        [
            new EntryPoint("Application", ApplicationStart) { Value = revit.Application },
            new EntryPoint("UIApplication", UiApplicationStart) { Value = revit.UIApplication },
            new EntryPoint("UIControlledApplication", UiControlledApplicationStart) { Value = revit.UIControlledApplication },
            new EntryPoint("UI components", RibbonStart)
            {
                Value = typeof(ComponentManager),
                Alias = nameof(ComponentManager),
                ChildLabel = "tab",
                GetChildren = GetTabs
            },
            new EntryPoint("Commands", CommandsStart) { GetChildren = GetCommands },
            new EntryPoint("Performance adviser", PerformanceAdviserStart)
            {
                Value = revit.PerformanceAdviser,
                Alias = nameof(PerformanceAdviser),
                ChildLabel = "rule",
                ChildPath = RulesStart,
                GetChildren = GetRules
            },
            new EntryPoint("Updaters", UpdatersStart) { GetChildren = GetUpdaters },
            new EntryPoint("Schemas", SchemasStart) { GetChildren = GetSchemas },
            new EntryPoint("External services", ExternalServicesStart) { GetChildren = GetExternalServices }
        ];
    }

    private static IReadOnlyList<EntryPoint> GetTabs()
    {
        return CreateItems(RibbonStart, RibbonContent.Tabs, static tab => tab.Title, static (tab, entryPoint) => entryPoint with
        {
            ChildLabel = "panel",
            GetChildren = () => GetPanels(tab, entryPoint.Path)
        });
    }

    private static IReadOnlyList<EntryPoint> GetPanels(RibbonTab tab, string path)
    {
        return CreateItems(path, [..tab.Panels], static panel => panel.Source?.AutomationName, static (panel, entryPoint) => entryPoint with
        {
            ChildLabel = "button",
            GetChildren = () => CreateItems(entryPoint.Path, RibbonContent.GetButtons(panel), static button => button.TextOverride)
        });
    }

    private IReadOnlyList<EntryPoint> GetCommands()
    {
        return
        [
            ..revit.Commands.Select(static commandId =>
            {
                var name = PostableCommands.FindName(commandId)!;

                return new EntryPoint(PostableCommands.SeparateWords(name), CommandsStart + ItemStep.FormatKey(name))
                {
                    Value = commandId,
                    Alias = name
                };
            })
        ];
    }

    private IReadOnlyList<EntryPoint> GetRules()
    {
        var adviser = revit.PerformanceAdviser;

        return CreateItems(RulesStart, [..adviser.GetAllRuleIds()], adviser.GetRuleName);
    }

    private IReadOnlyList<EntryPoint> GetUpdaters()
    {
        return CreateItems(UpdatersStart, [..revit.Updaters], static updater => updater.UpdaterName);
    }

    private IReadOnlyList<EntryPoint> GetSchemas()
    {
        return
        [
            ..revit.Schemas
                .OrderBy(static schema => schema.SchemaName, StringComparer.OrdinalIgnoreCase)
                .Select(static schema => new EntryPoint(schema.SchemaName, SchemasStart + ItemStep.FormatKey(schema.GUID.ToString()))
                {
                    Value = schema,
                    Alias = schema.GUID.ToString()
                })
        ];
    }

    private IReadOnlyList<EntryPoint> GetExternalServices()
    {
        return CreateItems(ExternalServicesStart, [..revit.ExternalServices], static service => service.Name);
    }

    /// <summary>
    ///     Creates the entry points of the items of a collection.
    /// </summary>
    /// <remarks>The path contains the name of an item. If another item has the same name, the path contains the index.</remarks>
    private static IReadOnlyList<EntryPoint> CreateItems<T>(string path, IReadOnlyList<T> items, Func<T, string?> getName, Func<T, EntryPoint, EntryPoint>? configure = null) where T : notnull
    {
        var names = items.Select(getName).ToList();
        var uniqueNames = names.GroupBy(static name => name ?? string.Empty).Where(static group => group.Count() == 1).Select(static group => group.Key).ToHashSet();
        var entryPoints = new List<EntryPoint>(items.Count);

        for (var i = 0; i < items.Count; i++)
        {
            // The name of a button can contain a line break, which a path in one line can't show
            var isKey = names[i] is { Length: > 0 } key && uniqueNames.Contains(key) && !key.Any(char.IsControl);
            var step = isKey ? ItemStep.FormatKey(names[i]!) : $"[{ValueText.Format(i)}]";
            var words = names[i]?.Split([' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries) ?? [];
            var entryPoint = new EntryPoint(words.Length > 0 ? string.Join(" ", words) : items[i].GetType().Name, path + step) { Value = items[i] };

            entryPoints.Add(configure is null ? entryPoint : configure.Invoke(items[i], entryPoint));
        }

        return entryPoints;
    }
}
