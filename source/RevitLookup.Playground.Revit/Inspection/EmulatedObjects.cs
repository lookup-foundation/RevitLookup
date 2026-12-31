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
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;
using Autodesk.Windows;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Playground.Revit.Descriptors;
using Application = Autodesk.Revit.ApplicationServices.Application;

namespace RevitLookup.Playground.Revit.Inspection;

/// <summary>
///     Reads the document, the number, and the texts of an object of the emulated Revit.
/// </summary>
internal sealed class EmulatedObjects : IRevitObjects<Document>
{
    /// <inheritdoc />
    public bool IsApplication(object value)
    {
        return value is Application;
    }

    /// <inheritdoc />
    public long? GetIdentifier(object value)
    {
        return value switch
        {
            Element element => element.Id.Value,
            Category category => category.Id.Value,
            ElementId elementId => elementId.Value,
            _ => null
        };
    }

    /// <inheritdoc />
    public object GetItemSource(object value)
    {
        return value switch
        {
            Type type when type == typeof(ComponentManager) => ComponentManager.Ribbon.Tabs,
            RibbonTab tab => tab.Panels,
            RibbonPanel panel => panel.Source.Items,
            _ => value
        };
    }

    /// <inheritdoc />
    public Document? GetDocument(object value)
    {
        return value switch
        {
            Document document => document,
            Element element => element.Document,
            Parameter parameter => parameter.m_proxy.Element?.Document.Object,
            Subelement subelement => subelement.Document,
            UIDocument uiDocument => uiDocument.Document,
            _ => null
        };
    }

    /// <inheritdoc />
    public Document? FindEventDocument(EventArgs eventArgs)
    {
        return eventArgs switch
        {
            RevitAPIPreDocEventArgs documentEventArgs => documentEventArgs.Document,
            RevitAPIPostDocEventArgs documentEventArgs => documentEventArgs.Document,
            DocumentChangedEventArgs changedEventArgs => changedEventArgs.GetDocument(),
            SelectionChangedEventArgs selectionEventArgs => selectionEventArgs.GetDocument(),
            _ => null
        };
    }

    /// <inheritdoc />
    public bool IsValid(object value)
    {
        return value switch
        {
            Document document => document.IsValidObject,
            Element element => element.IsValidObject,
            Parameter parameter => parameter.m_proxy.Element is not { Object.IsValidObject: false },
            _ => true
        };
    }

    /// <inheritdoc />
    public string? GetRowText(Descriptor? descriptor)
    {
        return (descriptor as SampleDescriptor)?.RowText;
    }

    /// <inheritdoc />
    public string? GetSummary(Descriptor? descriptor)
    {
        return (descriptor as SampleDescriptor)?.ReadSummary?.Invoke() is { Length: > 0 } summary ? summary : null;
    }
}
