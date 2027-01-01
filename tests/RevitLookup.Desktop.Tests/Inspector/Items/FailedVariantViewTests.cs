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

using System.Text.Json;
using Autodesk.Revit.DB;
using Avalonia.Controls;
using Avalonia.Input;
using LookupEngine.Abstractions.Decomposition;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Objects.Copying;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Tests.Inspector.Details;
using RevitLookup.Desktop.Tests.Objects.Menus;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Items;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class FailedVariantViewTests
{
    private const string MemberPath = "Samples[\"Sample 1\"].GetSegmentLength()";
    private const string Message = "The ElementId segmentId does not correspond to a valid section segment member.";

    [Test]
    public async Task Open_MemberWithFailedVariant_ShowsExceptionInRowOfVariant(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await OpenSegmentsAsync(desktop, cancellationToken);

        // Assert
        var fitting = GetItems(window)[1];
        var badges = FindRow(window, fitting).FindVisible<Badge>();
        using (Assert.Multiple())
        {
            await Assert.That(GetItems(window).Select(static row => row.Name)).IsEquivalentTo(["Duct", "Fitting", "Flex Duct"], CollectionOrdering.Matching);
            await Assert.That(GetItems(window).Select(static row => row.Value is ErrorValue)).IsEquivalentTo([false, true, false], CollectionOrdering.Matching);
            await Assert.That(fitting.Value).IsEqualTo(new ErrorValue { Type = "ArgumentException", Message = Message });
            await Assert.That(badges.Select(static badge => ((string)badge.Content!, (string)ToolTip.GetTip(badge)!))).IsEquivalentTo([("ArgumentException", Message)]);
        }
    }

    [Test]
    public async Task Press_EnterOnFailedVariant_OpensNothing(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSegmentsAsync(desktop, cancellationToken);
        var fitting = GetItems(window)[1];
        var path = window.Inspector.RequestedPath;

        // Act
        window.Click(FindRow(window, fitting));
        window.Press(PhysicalKey.Enter);
        await window.OpenMenuAsync(FindRow(window, fitting), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(fitting.CanOpen).IsFalse();
            await Assert.That(FindRow(window, fitting).FindVisible<Button>()).IsEmpty();
            await Assert.That(window.MenuTexts).IsNotEmpty().And.DoesNotContain(static text => text.StartsWith("Open Value"));
            await Assert.That(window.Inspector.RequestedPath).IsEqualTo(path);
        }
    }

    [Test]
    public async Task Select_FailedVariant_ShowsExceptionAndMessageInDetails(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSegmentsAsync(desktop, cancellationToken);

        // Act
        window.Inspector.CurrentStep!.SelectedRow = GetItems(window)[1];
        await window.WaitForDetailsAsync(cancellationToken);
        ConnectedDesktop.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.DetailsTexts[0]).IsEqualTo("Fitting");
            await Assert.That(window.DetailsValues.Keys).IsEquivalentTo(["Exception", "Message"], CollectionOrdering.Matching);
            await Assert.That(window.DetailsValues["Exception"]).IsEqualTo("Autodesk.Revit.Exceptions.ArgumentException");
            await Assert.That(window.DetailsValues["Message"]).IsEqualTo(Message);
        }
    }

    [Test]
    [Arguments("argumentexception")]
    [Arguments("Fitting")]
    public async Task SearchText_NameOrExceptionOfVariant_FindsRow(string searchText, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSegmentsAsync(desktop, cancellationToken);
        var step = window.Inspector.CurrentStep!;

        // Act
        step.SearchText = searchText;
        await window.WaitAsync(() => !step.CanCancel, cancellationToken);

        // Assert
        await Assert.That(GetItems(window).Select(static row => row.Name)).IsEquivalentTo(["Fitting"]);
    }

    [Test]
    [Arguments($"{MemberPath}[\"Fitting\"]", ComparisonLayout.List)]
    [Arguments($"{MemberPath}[1]", ComparisonLayout.List)]
    [Arguments($"{MemberPath}[\"Fitting\"]", ComparisonLayout.Table)]
    public async Task Search_PathOfFailedVariant_SelectsItInOpenMember(string path, ComparisonLayout layout, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Inspector.Comparison.Layout = layout;

        // Act
        await window.SearchAsync(path, cancellationToken);
        await window.WaitAsync(() => !window.IsReplacing && window.Inspector.CurrentStep!.SelectedRow is ItemRow, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Inspector.Path.Select(static step => step.Target.Name)).IsEquivalentTo(["Sample 1", "GetSegmentLength() (3)"], CollectionOrdering.Matching);
            await Assert.That(window.Inspector.CurrentStep!.SelectedRow!.Name).IsEqualTo("Fitting");
            await Assert.That(window.Explorer.Runner.ErrorMessage).IsNull();
        }
    }

    [Test]
    public async Task Open_VariantsInTable_ComparesVariantsWithoutException(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Walls;
        var variants = Variants.Values<Element>(3).Add(walls[0].Object, "Existing").Add(static () => throw new InvalidOperationException("The phase has no wall."), "Demolished").Add(walls[1].Object, "New");
        var window = await desktop.RequestWindowAsync(cancellationToken, new VariantOwner(variants));
        window.Resize(width: 1400, height: 1200);
        await window.WaitForMembersAsync(cancellationToken);
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;

        // Act
        window.GetMember(nameof(VariantOwner.Variants)).OpenCommand.Execute(null);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);

        // Assert
        var step = window.Comparison;
        var badges = window.ObjectTable.FindVisible<Badge>().Where(static badge => badge.DataContext is ErrorValue);
        using (Assert.Multiple())
        {
            await Assert.That(step.Rows).Count().IsEqualTo(3);
            await Assert.That(step.Failure).IsNull();
            await Assert.That(badges.Select(static badge => (string)badge.Content!)).IsEquivalentTo(["InvalidOperationException"]);
            await Assert.That(step.Table.Columns.Select(static column => column.Name)).Contains("Width").Because("the variant without a wall has no influence on the common members");
        }
    }

    [Test]
    public async Task Copy_JsonOfFailedVariant_ContainsExceptionInPlaceOfMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSegmentsAsync(desktop, cancellationToken);
        window.Inspector.CurrentStep!.SelectedRow = GetItems(window)[1];

        // Act
        var text = await window.Inspector.CreateCopyTextAsync(CopyFormat.Json);

        // Assert
        using var document = JsonDocument.Parse(text!);
        var exception = document.RootElement[0].GetProperty("$exception");
        using (Assert.Multiple())
        {
            await Assert.That(document.RootElement[0].EnumerateObject().Select(static property => property.Name)).IsEquivalentTo(["$exception"]);
            await Assert.That(exception.GetProperty("type").GetString()).IsEqualTo("Autodesk.Revit.Exceptions.ArgumentException");
            await Assert.That(exception.GetProperty("message").GetString()).IsEqualTo(Message);
        }
    }

    private static async Task<LookupWindow> OpenSegmentsAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Addin.EntryPoints.GetFirstSample().Value);
        window.Resize(width: 1400, height: 3000);
        await window.WaitForMembersAsync(cancellationToken);
        window.Members.First(static member => member.Member.Name is "GetSegmentLength").OpenCommand.Execute(null);
        await window.WaitAsync(() => window is { IsReplacing: false, Inspector.CurrentStep: ItemsStep { Rows.Count: 3 } step } && step.Rows.All(static row => row is ItemRow { IsUnread: false }), cancellationToken);
        ConnectedDesktop.RunJobs();

        return window;
    }

    private static ItemRow[] GetItems(LookupWindow window)
    {
        return [..window.Inspector.CurrentStep!.Rows.OfType<ItemRow>()];
    }

    private static ListBoxItem FindRow(LookupWindow window, ItemRow row)
    {
        return window.RowList.FindVisible<ListBoxItem>().Single(container => container.DataContext == row);
    }

    private sealed record VariantOwner(IVariant Variants);
}
