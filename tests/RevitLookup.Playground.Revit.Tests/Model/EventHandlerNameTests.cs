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

using System.ComponentModel;
using LookupEngine;
using LookupEngine.Options;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.RevitApi;

namespace RevitLookup.Playground.Revit.Tests.Model;

internal sealed class EventHandlerNameTests
{
    [Test]
    public async Task Create_TypeOfHandler_EqualsValueOfLookupEngine()
    {
        // Arrange
        var events = typeof(EventSource).GetEvents().ToDictionary(static eventInfo => eventInfo.Name, static eventInfo => eventInfo.EventHandlerType!.ToString());

        // Act
        var members = LookupComposer.Decompose(new EventSource(), new DecomposeOptions { IncludeEvents = true }).Members.Where(member => events.ContainsKey(member.Name)).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members).Count().IsEqualTo(events.Count);
            await Assert.That(members.Where(member => EventHandlerName.Create(events[member.Name]) != member.Value.Name).Select(static member => member.Name)).IsEmpty();
        }
    }

    [Test]
    [Arguments("System.EventHandler`1[Autodesk.Revit.DB.Events.DocumentChangedEventArgs]", "EventHandler<DocumentChangedEventArgs>")]
    [Arguments("System.EventHandler", "EventHandler")]
    [Arguments("System.Windows.DependencyPropertyChangedEventHandler", "DependencyPropertyChangedEventHandler")]
    public async Task Create_TypeOfHandler_RemovesNamespaces(string handlerType, string expectedName)
    {
        // Assert
        await Assert.That(EventHandlerName.Create(handlerType)).IsEqualTo(expectedName);
    }

    [Test]
    [Arguments(2021)]
    [Arguments(2027)]
    public async Task Create_EachEventOfRevit_StartsWithNameOfHandler(int revitVersion)
    {
        // Arrange
        string[] classes = ["Autodesk.Revit.ApplicationServices.Application", "Autodesk.Revit.DB.Document", "Autodesk.Revit.UI.UIApplication", "Autodesk.Windows.RibbonButton", "Autodesk.Windows.RibbonControl"];
        var catalog = new ApiCatalog(revitVersion);

        // Act
        var names = classes
            .SelectMany(catalog.GetHierarchy)
            .SelectMany(static type => type.Members)
            .Where(static member => member.Kind is MemberKind.Event)
            .Select(static member => EventHandlerName.Create(member.ReturnType!))
            .ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(names).Contains("EventHandler<DocumentChangedEventArgs>");
            await Assert.That(names.Where(static name => !name.Contains("EventHandler", StringComparison.Ordinal) || name.Any(static letter => letter is '.' or '`' or '['))).IsEmpty();
        }
    }

#pragma warning disable CS0067
    /// <summary>
    ///     Declares events with the types of handlers that .NET contains.
    /// </summary>
    private sealed class EventSource
    {
        public event EventHandler? Closed;

        public event EventHandler<EventArgs>? Updated;

        public event EventHandler<PropertyChangedEventArgs>? Edited;

        public event PropertyChangedEventHandler? PropertyChanged;
    }
#pragma warning restore CS0067
}
