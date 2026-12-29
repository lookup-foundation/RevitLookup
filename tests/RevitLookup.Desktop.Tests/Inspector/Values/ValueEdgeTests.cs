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

using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Media;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Icons;
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Desktop.Events;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Tests.Events;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Editing;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Values;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ValueEdgeTests
{
    [Test]
    public async Task Show_ValuesOfMembers_StartOnOneLine(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Addin.Revit.Session.Document!.GetElements("Materials")[0]);

        // Act
        window.Resize(width: 1400, height: 2400);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        var values = window.FindVisible<RowListView>().Single().FindVisible<ContentControl>().Where(control => control is { DataContext: MemberRow, Parent: Panel panel } && Grid.GetColumn(panel) == 2).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(values.SelectMany(value => value.FindVisible<Badge>())).IsNotEmpty();
            await Assert.That(values.Where(value => !value.FindVisible<Badge>().Any() && value.FindVisible<TextBlock>().Any())).IsNotEmpty();
            await Assert.That(values.Single(value => value.DataContext is MemberRow { Name: "Color" }).FindVisible<Control>().Where(IsDrawn)).IsNotEmpty();
            await Assert.That(values.Select(value => FindLeftEdge(window, value)).Distinct()).HasSingleItem();
        }
    }

    [Test]
    public async Task Show_ArgumentsOfEvent_StartOnOneLine(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);

        // Act
        DoorRenumbering.Run(desktop.Addin.Revit);
        await window.WaitForEventsAsync(count: 2, cancellationToken);
        await window.WaitAsync(() => events.Arguments.Content?.Members.Any(member => member.Items.Any(item => !item.IsPending)) is true, cancellationToken);

        // Assert
        var values = window.FindVisible<EventArgumentsView>().Single().FindVisible<ContentControl>().Where(control => control is { DataContext: EventMember or EventValue, Content: FormattedValue }).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(values.Where(value => value.DataContext is EventMember)).IsNotEmpty();
            await Assert.That(values.Where(value => value.DataContext is EventValue)).IsNotEmpty();
            await Assert.That(values.Select(value => FindLeftEdge(window, value)).Distinct()).HasSingleItem();
        }
    }

    private static double FindLeftEdge(MainWindow window, Control value)
    {
        return value.FindVisible<Control>().Where(IsDrawn).Min(control => Math.Round(window.GetPlace(control).X, digits: 1));
    }

    private static bool IsDrawn(Control control)
    {
        return control switch
        {
            TextBlock or Image or SymbolIcon => true,
            Border border => IsFilled(border.Background),
            ContentPresenter presenter => IsFilled(presenter.Background),
            _ => false
        };
    }

    private static bool IsFilled(IBrush? brush)
    {
        return brush is not null and not ISolidColorBrush { Color.A: 0 };
    }
}
