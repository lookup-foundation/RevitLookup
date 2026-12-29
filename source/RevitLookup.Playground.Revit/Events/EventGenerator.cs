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

using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.RevitApi;
using RevitLookup.Playground.Revit.Sessions;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Events;

/// <summary>
///     Creates random events with plausible arguments.
/// </summary>
/// <param name="revit">The Revit with the document.</param>
/// <param name="argumentTypes">The full names of the events with the full names of their arguments.</param>
/// <param name="seed">The seed of the random numbers. The same seed gives the same events for the same document.</param>
/// <remarks>The elements and the views come from the open document. Each event and each value of an enumeration has the same probability.</remarks>
internal sealed class EventGenerator(EmulatedRevit revit, IReadOnlyDictionary<string, string> argumentTypes, int seed)
{
    /// <summary>
    ///     The largest number of the elements in one collection.
    /// </summary>
    /// <remarks>The list of the events shows the first 12 items of a collection. Half of the collections are longer.</remarks>
    private const int MaxElementCount = 24;

    private const int ProgressUpperRange = 100;
    private const string DocumentType = "Autodesk.Revit.DB.Document";
    private const string ElementIdType = "Autodesk.Revit.DB.ElementId";
    private const string ProgressStageType = "Autodesk.Revit.DB.Events.ProgressStage";
    private const string StatusType = "Autodesk.Revit.DB.Events.RevitAPIEventStatus";

    private static readonly string?[] Callers = [null, "DoorTools.RenumberCommand.Execute", "SheetTools.ExportCommand.Execute"];
    private static readonly string[] Dialogs = ["TaskDialog_Save_File", "TaskDialog_Unresolved_References", "Dialog_Revit_DocWarnDialog"];
    private static readonly string[] Families = ["Single Flush", "Task Chair", "Downlight"];
    private static readonly string[] FileFormats = ["DWG", "DXF", "DGN", "DWFX", "IFC"];
    private static readonly string[] ModelCategories = ["Walls", "Doors", "Furniture", "Rooms"];
    private static readonly string[] Operations = ["Opening", "Regenerating", "Saving"];
    private static readonly string[] Projects = ["Snowdon Towers Sample Architectural.rvt", "Snowdon Towers Sample Structural.rvt", "Snowdon Towers Sample HVAC.rvt"];
    private static readonly string[] Transactions = ["Modify element attributes", "Move"];

    /// <summary>
    ///     The members that return elements only after one status of the action.
    /// </summary>
    private static readonly Dictionary<string, string> ResultStatuses = new()
    {
        ["GetFailedViewElementIds"] = "Failed",
        ["GetPrintedViewElementIds"] = "Succeeded",
        ["ImportedInstanceId"] = "Succeeded",
        ["NewElementTypeId"] = "Succeeded",
        ["NewFamilyId"] = "Succeeded"
    };

    private readonly EventDeclaration[] _declarations = argumentTypes.Select(pair => EventDeclaration.Create(pair.Key, revit.Catalog.GetHierarchy(pair.Value).ToArray())).ToArray();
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
            var document = revit.Session.Document;
            var declarations = _declarations.Where(declaration => names.Contains(declaration.Name) && (document is not null || !declaration.HasDocument)).ToArray();

            return declarations.Length == 0 ? null : Create(Select(declarations), document);
        });
    }

    private EmulatedEvent Create(EventDeclaration declaration, SampleDocument? document)
    {
        if (declaration.Name == EmulatedEvent.DocumentChanged && document is not null)
        {
            return EmulatedEvent.CreateDocumentChanged(CreateTransaction(document), document);
        }

        var family = Select(Families);
        var fileFormat = Select(FileFormats);
        var stage = Select(revit.Catalog.GetEnumerationNames(ProgressStageType)!);
        var status = Select(revit.Catalog.GetEnumerationNames(StatusType)!);
        var values = declaration.Members.ToDictionary(static member => member.Name, member => CreateValue(member));

        return new EmulatedEvent(declaration.Name) { CalledFrom = Select(Callers), Values = memberName => values.GetValueOrDefault(memberName) };

        SampleValue? CreateValue(ApiMember member)
        {
            return member switch
            {
                _ when ResultStatuses.TryGetValue(member.Name, out var resultStatus) && resultStatus != status => member.ReturnType == ElementIdType ? InvalidElementId : EmptyCollection,
                { Name: "Cancellable" } => declaration.IsCancellable,
                { Name: "IsCancelled" } => declaration.IsCancellable && NextBoolean(),
                { Name: "IsValidObject" } => true,
                { Name: "FamilyName" } => family,
                { Name: "FamilyPath" } => File($@"C:\Families\{family}.rfa"),
                { Name: "Format" } => Enumeration(fileFormat),
                { Name: "Path" } => File($@"C:\Projects\Export\{SelectName(GetElements("View", document)) ?? "Level 1"}.{fileFormat.ToLowerInvariant()}"),
                { Name: "Position" } => CreatePosition(stage),
                { ReturnType: ProgressStageType } => Enumeration(stage),
                { ReturnType: StatusType } => Enumeration(status),
                { ReturnType: "System.Boolean" } => NextBoolean(),
                { ReturnType: "System.Int32" } => CreateNumber(member.Name, document),
                { ReturnType: "System.String" } => CreateText(member.Name, document),
                { ReturnType: DocumentType } => document is null ? NullObject : document,
                { ReturnType: ElementIdType or "Autodesk.Revit.DB.View" } => GetElements(member.Name, document) is { Count: > 0 } elements ? Select(elements) : InvalidElementId,
                _ when member.ReturnType!.EndsWith($"[{ElementIdType}]", StringComparison.Ordinal) => Collection(SelectElements(GetElements(member.Name, document))),
                _ when revit.Catalog.GetEnumerationNames(member.ReturnType!) is { } enumerationNames => Enumeration(Select(enumerationNames)),
                _ => null
            };
        }
    }

    private ModelTransaction CreateTransaction(SampleDocument document)
    {
        return _random.Next(3) switch
        {
            0 => new ModelTransaction { Name = "Renumber doors", ModifiedElements = SelectElements(document.GetElements("Doors")), CalledFrom = "DoorTools.RenumberCommand.Execute" },
            1 => new ModelTransaction { Name = "Delete Selection", DeletedElements = SelectElements(document.GetElements(Select(ModelCategories))) },
            _ => new ModelTransaction { Name = Select(Transactions), ModifiedElements = SelectElements(document.GetElements(Select(ModelCategories))) }
        };
    }

    private int CreatePosition(string stage)
    {
        return stage switch
        {
            "Started" => 0,
            "Finished" => ProgressUpperRange,
            _ => _random.Next(ProgressUpperRange + 1)
        };
    }

    private SampleValue? CreateNumber(string memberName, SampleDocument? document)
    {
        var viewCount = GetElements("View", document).Count;

        return memberName switch
        {
            "DocumentId" => 1,
            "LowerRange" => 0,
            "UpperRange" => ProgressUpperRange,
            "Index" => _random.Next(viewCount),
            "TotalViews" => viewCount,
            _ => default(SampleValue?)
        };
    }

    private SampleValue? CreateText(string memberName, SampleDocument? document)
    {
        return memberName switch
        {
            "Caption" => Select(Operations),
            "Comments" => Select(Transactions),
            "DialogId" => Select(Dialogs),
            "Formula" => "Width / 2",
            "LinkedResourcePathName" or "OriginalPath" or "PathName" => File($@"C:\Projects\{Select(Projects)}"),
            "Location" => File($@"\\Server\Projects\{Select(Projects)}"),
            "NewName" => $"{SelectName(GetElements("ElementType", document)) ?? "Single Flush"} 2",
            "Template" => File(@"C:\ProgramData\Autodesk\Templates\Default.rte"),
            _ => default(SampleValue?)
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
    private sealed record EventDeclaration(string Name, IReadOnlyList<ApiMember> Members, bool HasDocument, bool IsCancellable)
    {
        public static EventDeclaration Create(string name, IReadOnlyList<ApiType> hierarchy)
        {
            var members = hierarchy
                .SelectMany(static type => type.Members)
                .Where(static member => member is { Kind: MemberKind.Property or MemberKind.Method, IsPrivate: false, IsStatic: false, Parameters: null, ReturnType: not "System.Void" })
                .DistinctBy(static member => member.Name)
                .ToArray();

            return new EventDeclaration(name, members, members.Any(static member => member.ReturnType == DocumentType), EmulatedEvent.IsCancellable(name));
        }
    }
}
