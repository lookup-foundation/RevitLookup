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

using System.Reflection;
using Autodesk.Revit.DB.Events;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Playground.Revit.Events;

/// <summary>
///     Creates random events with plausible arguments.
/// </summary>
/// <param name="revit">The Revit with the document.</param>
/// <param name="argumentTypes">The full names of the events with the classes of their arguments.</param>
/// <param name="seed">The seed of the random numbers. The same seed gives the same events for the same document.</param>
/// <remarks>The elements and the views come from the open document. Each event and each value of an enumeration has the same probability.</remarks>
internal sealed class EventGenerator(EmulatedRevit revit, IReadOnlyDictionary<string, Type> argumentTypes, int seed)
{
    /// <summary>
    ///     The largest number of the elements in one collection.
    /// </summary>
    /// <remarks>The list of the events shows the first 12 items of a collection. Half of the collections are longer.</remarks>
    private const int MaxElementCount = 24;

    private const int ProgressUpperRange = 100;

    private static readonly string?[] Callers = [null, "DoorTools.RenumberCommand.Execute", "SheetTools.ExportCommand.Execute"];
    private static readonly string[] Dialogs = ["TaskDialog_Save_File", "TaskDialog_Unresolved_References", "Dialog_Revit_DocWarnDialog"];
    private static readonly string[] Families = ["Single Flush", "Task Chair", "Downlight"];
    private static readonly ImportExportFileFormat[] FileFormats = [ImportExportFileFormat.DWG, ImportExportFileFormat.DXF, ImportExportFileFormat.DGN, ImportExportFileFormat.DWFX, ImportExportFileFormat.IFC];
    private static readonly string[] ModelCategories = ["Walls", "Doors", "Furniture", "Rooms"];
    private static readonly string[] Operations = ["Opening", "Regenerating", "Saving"];
    private static readonly string[] Projects = ["Snowdon Towers Sample Architectural.rvt", "Snowdon Towers Sample Structural.rvt", "Snowdon Towers Sample HVAC.rvt"];
    private static readonly string[] Transactions = ["Modify element attributes", "Move"];

    /// <summary>
    ///     The members that return elements only after one status of the action.
    /// </summary>
    private static readonly Dictionary<string, RevitAPIEventStatus> ResultStatuses = new()
    {
        ["GetFailedViewElementIds"] = RevitAPIEventStatus.Failed,
        ["GetPrintedViewElementIds"] = RevitAPIEventStatus.Succeeded,
        ["ImportedInstanceId"] = RevitAPIEventStatus.Succeeded,
        ["NewElementTypeId"] = RevitAPIEventStatus.Succeeded,
        ["NewFamilyId"] = RevitAPIEventStatus.Succeeded
    };

    private readonly EventDeclaration[] _declarations = argumentTypes.Select(pair => EventDeclaration.Create(pair.Key, pair.Value)).ToArray();
    private readonly Random _random = new(seed);

    /// <summary>
    ///     Creates the next event.
    /// </summary>
    /// <param name="names">The full names of the events to choose from.</param>
    /// <returns>The event, or <see langword="null" /> if all events have a document and no document is open.</returns>
    public EmulatedEvent? Create(IReadOnlySet<string> names)
    {
        return revit.Run(() =>
        {
            var document = revit.Session.ActiveDocument;
            var declarations = _declarations.Where(declaration => names.Contains(declaration.Name) && (document is not null || !declaration.HasDocument)).ToArray();

            return declarations.Length == 0 ? null : Create(Select(declarations), document);
        });
    }

    private EmulatedEvent Create(EventDeclaration declaration, SampleDocument? document)
    {
        if (declaration.Name == EmulatedEvent.DocumentChanged && document is not null)
        {
            return EmulatedEvent.CreateDocumentChanged(CreateTransaction(document));
        }

        var family = Select(Families);
        var fileFormat = Select(FileFormats);
        var stage = Select(Enum.GetValues<ProgressStage>());
        var status = Select(Enum.GetValues<RevitAPIEventStatus>());
        var values = declaration.Members.ToDictionary(static member => member.Name, member => CreateValue(member.Name, member.Type));

        return new EmulatedEvent(declaration.Name) { CalledFrom = Select(Callers), Values = memberName => values.GetValueOrDefault(memberName) };

        object? CreateValue(string memberName, Type type)
        {
            return memberName switch
            {
                _ when ResultStatuses.TryGetValue(memberName, out var resultStatus) && resultStatus != status => null,
                "Cancellable" => declaration.IsCancellable,
                "IsCancelled" => declaration.IsCancellable && NextBoolean(),
                "FamilyName" => family,
                "FamilyPath" => $@"C:\Families\{family}.rfa",
                "Format" => fileFormat,
                "Path" => $@"C:\Projects\Export\{SelectName(GetElements("View", document)) ?? "Level 1"}.{fileFormat.ToString().ToLowerInvariant()}",
                "Position" => CreatePosition(stage),
                _ when type == typeof(ProgressStage) => stage,
                _ when type == typeof(RevitAPIEventStatus) => status,
                _ when type == typeof(bool) => NextBoolean(),
                _ when type == typeof(int) => CreateNumber(memberName, document),
                _ when type == typeof(string) => CreateText(memberName, document),
                _ when type == typeof(Document) => document?.Object,
                _ when type == typeof(ElementId) => SelectElement().ObjectId,
                _ when type == typeof(View) => SelectElement()?.Object,
                _ when type.IsAssignableTo(typeof(IEnumerable<ElementId>)) => SelectElements(GetElements(memberName, document)).Select(static element => element.ObjectId),
                _ when type.IsEnum => Select(Enum.GetValuesAsUnderlyingType(type).Cast<int>().Select(value => Enum.ToObject(type, value)).ToArray()),
                _ => null
            };

            SampleElement? SelectElement()
            {
                return GetElements(memberName, document) is { Count: > 0 } elements ? Select(elements) : null;
            }
        }
    }

    private ModelTransaction CreateTransaction(SampleDocument document)
    {
        return _random.Next(3) switch
        {
            0 => new ModelTransaction { Name = "Renumber doors", Document = document, ModifiedElements = SelectElements(document.GetElements("Doors")), CalledFrom = "DoorTools.RenumberCommand.Execute" },
            1 => new ModelTransaction { Name = "Delete Selection", Document = document, DeletedElements = SelectElements(document.GetElements(Select(ModelCategories))) },
            _ => new ModelTransaction { Name = Select(Transactions), Document = document, ModifiedElements = SelectElements(document.GetElements(Select(ModelCategories))) }
        };
    }

    private int CreatePosition(ProgressStage stage)
    {
        return stage switch
        {
            ProgressStage.Started => 0,
            ProgressStage.Finished => ProgressUpperRange,
            _ => _random.Next(ProgressUpperRange + 1)
        };
    }

    private int CreateNumber(string memberName, SampleDocument? document)
    {
        var viewCount = GetElements("View", document).Count;

        return memberName switch
        {
            "DocumentId" => 1,
            "LowerRange" => 0,
            "UpperRange" => ProgressUpperRange,
            "Index" => _random.Next(viewCount),
            "TotalViews" => viewCount,
            _ => 0
        };
    }

    private string? CreateText(string memberName, SampleDocument? document)
    {
        return memberName switch
        {
            "Caption" => Select(Operations),
            "Comments" => Select(Transactions),
            "DialogId" => Select(Dialogs),
            "Formula" => "Width / 2",
            "LinkedResourcePathName" or "OriginalPath" or "PathName" => $@"C:\Projects\{Select(Projects)}",
            "Location" => $@"\\Server\Projects\{Select(Projects)}",
            "NewName" => $"{SelectName(GetElements("ElementType", document)) ?? "Single Flush"} 2",
            "Template" => @"C:\ProgramData\Autodesk\Templates\Default.rte",
            _ => null
        };
    }

    /// <summary>
    ///     Finds the elements that a member can return.
    /// </summary>
    private IReadOnlyList<SampleElement> GetElements(string memberName, SampleDocument? document)
    {
        return memberName switch
        {
            _ when document is null => [],
            _ when memberName.Contains("View", StringComparison.Ordinal) => document.GetElements("Views"),
            "ImportedInstanceId" => document.GetElements("Generic Models"),
            "ParameterId" => [],
            "ResourceTypeId" => document.GetElementTypes("RVT Links"),
            _ when memberName.Contains("PartType", StringComparison.Ordinal) => document.GetElementTypes("Ducts"),
            _ when memberName.Contains("ElementType", StringComparison.Ordinal) || memberName.Contains("Family", StringComparison.Ordinal) => document.GetElementTypes("Doors"),
            _ => document.GetElements(Select(ModelCategories))
        };
    }

    private SampleElement[] SelectElements(IReadOnlyList<SampleElement> elements)
    {
        return elements.Skip(_random.Next(elements.Count)).Take(_random.Next(1, MaxElementCount + 1)).ToArray();
    }

    private string? SelectName(IReadOnlyList<SampleElement> elements)
    {
        return elements.Count == 0 ? null : Select(elements).Name;
    }

    private TItem Select<TItem>(IReadOnlyList<TItem> items)
    {
        return items[_random.Next(items.Count)];
    }

    private bool NextBoolean()
    {
        return _random.Next(2) == 0;
    }

    /// <summary>
    ///     Represents an event with the members of its arguments.
    /// </summary>
    private sealed record EventDeclaration(string Name, IReadOnlyList<(string Name, Type Type)> Members, bool HasDocument, bool IsCancellable)
    {
        public static EventDeclaration Create(string name, Type argumentsType)
        {
            (string Name, Type Type)[] members =
            [
                .. argumentsType.GetProperties().Select(static property => (property.Name, property.PropertyType)),
                .. argumentsType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Where(static method => !method.IsSpecialName && method.DeclaringType != typeof(object) && method.ReturnType != typeof(void))
                    .Select(static method => (method.Name, method.ReturnType))
            ];

            return new EventDeclaration(name, members, members.Any(static member => member.Type == typeof(Document)), EmulatedEvent.IsCancellable(name));
        }
    }
}
