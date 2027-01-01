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
using RevitLookup.Desktop.Inspector.Members.Filters;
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
        await desktop.OpenSampleAsync();
        await window.WaitAsync(() => window.ViewModel.Section is Section.Application, cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);
        var memberListState = window.Inspector.MemberList;

        // Act
        memberListState.HasFields = hasFields;
        memberListState.HasPrivateMembers = hasPrivateMembers;
        memberListState.HasRootMembers = hasRootMembers;
        memberListState.HasStaticMembers = hasStaticMembers;
        ConnectedDesktop.RunJobs();
        await window.WaitForMembersAsync(cancellationToken);
        MemberKey[] objectMembers = [..GetMembers(window).Where(HasPath)];
        window.Click(window.FindRow("Sample 1"));
        await window.SelectAsync(window.FindRow("Sample 3"), cancellationToken, RawInputModifiers.Shift);
        await window.WaitForSetAsync(objectCount: 3, cancellationToken);

        // Assert
        await Assert.That(GetMembers(window)).IsEquivalentTo(objectMembers, CollectionOrdering.Matching);
    }

    [Test]
    public async Task HasFields_OpenSet_ReadsAndRemovesFields(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenCountersAsync(desktop, cancellationToken);
        var previousMembers = GetMembers(window);

        // Act
        window.Inspector.MemberList.HasFields = true;
        await window.WaitAsync(() => window.Comparison is { IsReading: false, Comparison.Filter.IncludeFields: true }, cancellationToken);
        ConnectedDesktop.RunJobs();
        var field = window.GetComparedMemberRow("Number");
        window.Inspector.MemberList.HasFields = false;
        ConnectedDesktop.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(previousMembers).DoesNotContain(field.Key);
            await Assert.That(field.Values.Frequencies.Select(static frequency => frequency.Text)).IsEquivalentTo(new string?[] { "1", "2" });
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
        await Assert.That(window.GetComparedMemberRow("NextNumber").Values.HasOneValue).IsTrue().Because("each reading returns another number");
    }

    [Test]
    public async Task HasMethodsWithParameters_SeveralObjects_ChangesNoVisibleOption(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForSummaryAsync(cancellationToken);
        window.Inspector.MemberList.HasMethodsWithParameters = true;
        var isChangedForObject = window.Inspector.IsFilterChanged;
        var objectOptions = FindOptions(window);

        // Act
        desktop.Addin.Selection.Select([..desktop.Walls.Take(2)]);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);
        var isChangedForSet = window.Inspector.IsFilterChanged;
        window.Inspector.MemberList.HasPrivateMembers = true;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isChangedForObject).IsTrue();
            await Assert.That(isChangedForSet).IsFalse();
            await Assert.That(window.Inspector.IsFilterChanged).IsTrue();
            await Assert.That(objectOptions).IsEquivalentTo(new string?[] { "Fields", "Inherited from Object", "Methods with parameters", "Non-public", "Static" }, CollectionOrdering.Matching);
            await Assert.That(FindOptions(window)).IsEquivalentTo(new string?[] { "Fields", "Inherited from Object", "Non-public", "Static" }, CollectionOrdering.Matching);
        }
    }

    private static async Task<LookupWindow> OpenCountersAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, new Counter(1), new Counter(2));
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);

        return window;
    }

    private static bool HasPath(MemberKey member)
    {
        return member is not { Kind: MemberKind.Field, Title: "HandledEvent" or "UnhandledEvent" or "StaticEvent" } && !member.Title.Contains('.');
    }

    private static MemberKey[] GetMembers(LookupWindow window)
    {
        return [..window.Inspector.CurrentStep!.Rows.OfType<MemberRowBase>().Where(static row => row.Declaration is { State: not MemberState.Disabled, Name: not "MemberwiseClone" }).Select(static row => row.Key)];
    }

    private static string?[] FindOptions(LookupWindow window)
    {
        var button = window.FindVisible<Button>().Single(static button => button.Flyout is Flyout { Content: MemberFilterView });
        button.Flyout!.ShowAt(button);
        ConnectedDesktop.RunJobs();
        string?[] options = [..((MemberFilterView)((Flyout)button.Flyout).Content!).FindVisible<CheckBox>().Select(static option => option.Content as string)];
        button.Flyout.Hide();
        ConnectedDesktop.RunJobs();

        return options;
    }

    [UsedImplicitly(ImplicitUseTargetFlags.Members)]
    private sealed class Counter(int number)
    {
        private static int _lastNumber;

        public readonly int Number = number;

        public static int NextNumber => Interlocked.Increment(ref _lastNumber);
    }
}
