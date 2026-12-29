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

using RevitLookup.Backend.Inspection.EntryPoints;

namespace RevitLookup.Backend.Tests.Inspection.Model;

/// <summary>
///     Represents the objects that the API of a fake Revit starts from: an application, a ribbon, two rules, and a group of commands.
/// </summary>
internal sealed class FakeEntryPoints : IRevitEntryPoints
{
    private readonly SampleRibbon _ribbon = new();

    /// <inheritdoc />
    public EntryPoint Root => new("Autodesk Revit 2027", "Revit")
    {
        Value = this,
        GetChildren = () =>
        [
            new EntryPoint("SampleColor", "Application") { Value = new SampleColor() },
            new EntryPoint("UI components", "Ribbon") { Value = _ribbon, Alias = "ComponentManager", ChildLabel = "tab", GetChildren = GetTabs },
            new EntryPoint("Commands", "Commands") { GetChildren = GetCommands },
            new EntryPoint("Performance adviser", "PerformanceAdviser") { ChildPath = "Rules", GetChildren = GetRules }
        ]
    };

    /// <inheritdoc />
    public object? Find(string pathStart)
    {
        return pathStart == "Ribbon" ? _ribbon : null;
    }

    /// <inheritdoc />
    public bool IsApplicationObject(object value)
    {
        return value is SampleRibbon;
    }

    private IReadOnlyList<EntryPoint> GetTabs()
    {
        return [.._ribbon.Tabs.Select(static tab => new EntryPoint(tab, $"Ribbon[\"{tab}\"]")
        {
            Value = new SampleLayer(tab, width: 0),
            ChildLabel = "button",
            GetChildren = () => [new EntryPoint("Wall", $"Ribbon[\"{tab}\"][\"Wall\"]") { Value = new SampleLayer("Wall", width: 0) }]
        })];
    }

    private static IReadOnlyList<EntryPoint> GetCommands()
    {
        return
        [
            new EntryPoint("Architectural Wall", "Commands[\"ArchitecturalWall\"]") { Value = new SampleLength(1), Alias = "ArchitecturalWall" },
            new EntryPoint("Door", "Commands[\"Door\"]") { Value = new SampleLength(2), Alias = "Door" }
        ];
    }

    private static IReadOnlyList<EntryPoint> GetRules()
    {
        return
        [
            new EntryPoint("Views with shadows", "Rules[\"Views with shadows\"]") { Value = new SampleRule(isEnabled: true) },
            new EntryPoint("Unused materials", "Rules[\"Unused materials\"]") { Value = new SampleRule(isEnabled: false) }
        ];
    }
}
