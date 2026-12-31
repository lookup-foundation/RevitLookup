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

using System.Windows.Media.Imaging;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.DB.ExtensibleStorage;
using Autodesk.Revit.DB.ExternalService;
using Autodesk.Revit.UI;
using RevitLookup.Inspection.EntryPoints;
using RevitLookup.Playground.Revit.Model.Session;
using MediaColor = System.Windows.Media.Color;
using RibbonItem = Autodesk.Windows.RibbonItem;
using RibbonPanel = Autodesk.Windows.RibbonPanel;
using RibbonTab = Autodesk.Windows.RibbonTab;

namespace RevitLookup.Playground.Revit.Descriptors;

/// <summary>
///     Describes the document, the registered objects of Revit, the ribbon, the colors, and the images.
/// </summary>
internal static class ApplicationDescriptors
{
    /// <summary>
    ///     Gets the map of the classes.
    /// </summary>
    public static DescriptorMap Default { get; } = new DescriptorMapBuilder()
        .Add<Document>(static document => new SampleDescriptor(document.Title) { ConfigureMembers = static members => members.Member(nameof(Document.Close)).Defer() })
        .Add<DocumentChangedEventArgs>(static eventArgs => new SampleDescriptor
        {
            Description = $"{string.Join(", ", eventArgs.GetTransactionNames())}: {eventArgs.GetAddedElementIds().Count} added, {eventArgs.GetModifiedElementIds().Count} modified, {eventArgs.GetDeletedElementIds().Count} deleted"
        })
        .Add<PerformanceAdviserRuleId>(static ruleId => DescribeRule(PerformanceAdviser.GetPerformanceAdviser(), ruleId))
        .Add<FailureMessage>(static message => new SampleDescriptor(message.GetDescriptionText()))
        .Add<UpdaterInfo>(static updater => new SampleDescriptor(updater.UpdaterName) { RowText = updater.ApplicationName, ReadSummary = () => updater.AdditionalInformation })
        .Add<Schema>(static schema => new SampleDescriptor(schema.SchemaName, $"{schema.GUID}") { RowText = schema.VendorId, ReadSummary = () => schema.Documentation })
        .Add<Field>(static field => new SampleDescriptor(field.FieldName))
        .Add<ExternalService>(static service => new SampleDescriptor(service.Name, $"{service.ServiceId.Guid}") { RowText = $"{service.NumberOfServers} servers", ReadSummary = () => service.Description })
        .Add<RevitCommandId>(static commandId => new SampleDescriptor(PostableCommands.SeparateWords($"{commandId.m_proxy}"), $"{commandId.m_proxy}") { RowText = SampleCommands.FindShortcut(commandId.Name) })
        .Add<RibbonTab>(static tab => new SampleDescriptor(tab.Title, tab.Id))
        .Add<RibbonPanel>(static panel => new SampleDescriptor(panel.Source.Title, panel.Source.Id))
        .Add<RibbonItem>(static item => new SampleDescriptor(item.Text, item.Id))
        .Add<Color>(static color => new SampleDescriptor(color.IsValid ? $"#{color.Red:X2}{color.Green:X2}{color.Blue:X2}" : "The color represents uninitialized/invalid value"))
        .Add<MediaColor>(static color => new SampleDescriptor($"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}"))
        .Add<BitmapSource>(static image => new SampleDescriptor { FindPreview = () => image })
        .Build();

    private static SampleDescriptor DescribeRule(PerformanceAdviser adviser, PerformanceAdviserRuleId ruleId)
    {
        return new SampleDescriptor(adviser.GetRuleName(ruleId), $"{ruleId.Guid}")
        {
            RowText = adviser.IsRuleEnabled(ruleId) ? null : "Off",
            ReadSummary = () => adviser.GetRuleDescription(ruleId)
        };
    }
}
