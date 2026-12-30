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
using Avalonia.Input;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class AdditionalMembersTests
{
    [Test]
    [Arguments(false, false, false, false)]
    [Arguments(false, false, false, true)]
    [Arguments(true, false, false, false)]
    [Arguments(false, true, false, false)]
    [Arguments(true, true, true, true)]
    public async Task ChangeOptions_SeveralObjects_ListsSameMembersAsOneObject(bool hasFields, bool hasPrivateMembers, bool hasRootMembers, bool hasStaticMembers, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1400, height: 1000);
        await desktop.Addin.Window.OpenAsync([desktop.Addin.EntryPoints.GetFirstSample()]);
        await window.WaitAsync(() => window.ViewModel.Section is Section.Revit, cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);
        var options = window.Inspector.Options;

        // Act
        options.HasFields = hasFields;
        options.HasPrivateMembers = hasPrivateMembers;
        options.HasRootMembers = hasRootMembers;
        options.HasStaticMembers = hasStaticMembers;
        ConnectedDesktop.Settle();
        await window.WaitForMembersAsync(cancellationToken);
        MemberKey[] membersOfObject = [..GetMembers(window).Where(HasPath)];
        window.Click(window.FindRow("Sample 1"));
        await window.SelectAsync(window.FindRow("Sample 3"), cancellationToken, RawInputModifiers.Shift);
        await window.WaitForSetAsync(objectCount: 3, cancellationToken);

        // Assert
        await Assert.That(GetMembers(window)).IsEquivalentTo(membersOfObject, CollectionOrdering.Matching);
    }

    [Test]
    public async Task HasFields_OpenSet_ReadsAndRemovesFields(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenCountersAsync(desktop, cancellationToken);
        var previousMembers = GetMembers(window);

        // Act
        window.Inspector.Options.HasFields = true;
        await window.WaitAsync(() => window.Comparison is { IsReading: false, Comparison.Filter.IncludeFields: true }, cancellationToken);
        ConnectedDesktop.Settle();
        var field = window.GetComparedRow("Number");
        window.Inspector.Options.HasFields = false;
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(previousMembers).DoesNotContain(field.Key);
            await Assert.That(field.Values.Shares.Select(static share => share.Text)).IsEquivalentTo(new string?[] { "1", "2" });
            await Assert.That(GetMembers(window)).IsEquivalentTo(previousMembers, CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task HasStaticMembers_ObjectsOfOneClass_ReadsStaticMemberOnce(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await OpenCountersAsync(desktop, cancellationToken);

        // Assert
        await Assert.That(window.GetComparedRow("NextNumber").Values.HasOneValue).IsTrue().Because("each reading returns another number");
    }

    [Test]
    public async Task HasMethodsWithParameters_SeveralObjects_ChangesNoVisibleOption(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForSummaryAsync(cancellationToken);
        window.Inspector.Options.HasMethodsWithParameters = true;
        var isChangedForObject = window.Inspector.IsFilterChanged;
        var optionsOfObject = FindOptions(window);

        // Act
        desktop.Addin.Selection.Select([..desktop.Walls.Take(2)]);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);
        var isChangedForSet = window.Inspector.IsFilterChanged;
        window.Inspector.Options.HasPrivateMembers = true;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isChangedForObject).IsTrue();
            await Assert.That(isChangedForSet).IsFalse();
            await Assert.That(window.Inspector.IsFilterChanged).IsTrue();
            await Assert.That(optionsOfObject).IsEquivalentTo(new string?[] { "Fields", "Inherited from Object", "Methods with parameters", "Non-public", "Static" }, CollectionOrdering.Matching);
            await Assert.That(FindOptions(window)).IsEquivalentTo(new string?[] { "Fields", "Inherited from Object", "Non-public", "Static" }, CollectionOrdering.Matching);
        }
    }

    private static async Task<MainWindow> OpenCountersAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, new Counter(1), new Counter(2));
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);

        return window;
    }

    // A path finds an event before the private field of the event, and the name of an explicit implementation is a path of several members
    private static bool HasPath(MemberKey member)
    {
        return member is not { Kind: MemberKind.Field, Title: "HandledEvent" or "UnhandledEvent" or "StaticEvent" } && !member.Title.Contains('.');
    }

    // A comparison contains neither a disabled member nor MemberwiseClone(), whose value is another object after each call
    private static MemberKey[] GetMembers(MainWindow window)
    {
        return [..window.Inspector.CurrentStep!.Rows.OfType<DeclaredRow>().Where(static row => row.Declaration is { State: not MemberState.Disabled, Name: not "MemberwiseClone" }).Select(static row => row.Key)];
    }

    private static string?[] FindOptions(MainWindow window)
    {
        var button = window.FindVisible<Button>().Single(static button => button.Flyout is Flyout { Content: MemberFilterView });
        button.Flyout!.ShowAt(button);
        ConnectedDesktop.Settle();
        string?[] options = [..((MemberFilterView)((Flyout)button.Flyout).Content!).FindVisible<CheckBox>().Select(static option => option.Content as string)];
        button.Flyout.Hide();
        ConnectedDesktop.Settle();

        return options;
    }

    private sealed class Counter(int number)
    {
        private static int _lastNumber;

        public readonly int Number = number;

        public static int NextNumber => Interlocked.Increment(ref _lastNumber);
    }
}
