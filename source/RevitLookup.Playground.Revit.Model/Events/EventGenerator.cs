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

using Autodesk.Revit.DB.Events;
using Bogus;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Playground.Revit.Model.Events;

/// <summary>
///     Creates random events with plausible arguments.
/// </summary>
/// <param name="revit">The Revit with the document.</param>
/// <param name="argumentTypes">The full names of the events with the classes of their arguments.</param>
/// <remarks>
///     The elements and the views come from the open document. Each event has the same probability.
///     The same document gives the same events, therefore a defect of the window repeats after a restart of the emulator.
/// </remarks>
internal sealed class EventGenerator(EmulatedRevit revit, IReadOnlyDictionary<string, Type> argumentTypes)
{
    /// <summary>
    ///     The largest number of the elements in one collection.
    /// </summary>
    /// <remarks>The list of the events shows the first 12 items of a collection. Half of the collections are longer.</remarks>
    private const int MaxElementCount = 24;

    private const int ProgressUpperRange = 100;

    private static readonly string?[] Callers = [null, "DoorTools.RenumberCommand.Execute", "SheetTools.ExportCommand.Execute"];
    private static readonly string[] Dialogs = ["TaskDialog_Save_File", "TaskDialog_Unresolved_References", "Dialog_Revit_DocWarnDialog"];
    private static readonly string[] ModelCategories = ["Walls", "Doors", "Furniture", "Rooms"];
    private static readonly string[] Operations = ["Opening", "Regenerating", "Saving"];

    private readonly Randomizer _random = SampleRandom.Create("Events");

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
            var availableNames = argumentTypes.Where(pair => names.Contains(pair.Key) && (document is not null || !HasDocument(pair.Value))).Select(static pair => pair.Key).ToArray();

            return availableNames.Length == 0 ? null : Create(Select(availableNames), document);
        });
    }

    private EmulatedEvent Create(string name, SampleDocument? document)
    {
        if (name == EmulatedEvent.DocumentChanged)
        {
            return EmulatedEvent.CreateDocumentChanged(CreateTransaction(document!));
        }

        var views = document?.GetElements("Views") ?? [];
        var fileFormat = Select(Enum.GetValues<ImportExportFileFormat>());
        var values = new Dictionary<string, object?>
        {
            ["Caption"] = Select(Operations),
            ["CurrentActiveView"] = SelectView()?.Object,
            ["DialogId"] = Select(Dialogs),
            ["DocumentId"] = 1,
            ["Format"] = fileFormat,
            ["GetSelectedElements"] = document is null ? null : SelectElements(document).Select(static element => element.ObjectId).ToArray(),
            ["IsCancelled"] = EmulatedEvent.IsCancellable(name) && _random.Bool(),
            ["Path"] = $@"C:\Projects\Export\{SelectView()?.Name ?? "Level 1"}.{fileFormat.ToString().ToLowerInvariant()}",
            ["Position"] = _random.Int(0, ProgressUpperRange),
            ["PreviousActiveView"] = SelectView()?.Object,
            ["Stage"] = Select(Enum.GetValues<ProgressStage>()),
            ["Status"] = Select(Enum.GetValues<RevitAPIEventStatus>()),
            ["UpperRange"] = ProgressUpperRange
        };

        return new EmulatedEvent(name) { CalledFrom = Select(Callers), Values = values.GetValueOrDefault };

        SampleElement? SelectView()
        {
            return views.Count == 0 ? null : Select(views);
        }
    }

    private ModelTransaction CreateTransaction(SampleDocument document)
    {
        return _random.Int(0, 2) switch
        {
            0 => new ModelTransaction { Name = "Renumber doors", Document = document, ModifiedElements = SelectElements(document), CalledFrom = "DoorTools.RenumberCommand.Execute" },
            1 => new ModelTransaction { Name = "Delete Selection", Document = document, DeletedElements = SelectElements(document) },
            _ => new ModelTransaction { Name = "Move", Document = document, ModifiedElements = SelectElements(document) }
        };
    }

    private SampleElement[] SelectElements(SampleDocument document)
    {
        var elements = document.GetElements(Select(ModelCategories));

        return elements.Count == 0 ? [] : elements.Skip(_random.Int(0, elements.Count - 1)).Take(_random.Int(1, MaxElementCount)).ToArray();
    }

    private TItem Select<TItem>(IReadOnlyList<TItem> items)
    {
        return items[_random.Int(0, items.Count - 1)];
    }

    private static bool HasDocument(Type argumentsType)
    {
        return argumentsType.GetProperty("Document") is not null || argumentsType.GetMethod("GetDocument") is not null;
    }
}
