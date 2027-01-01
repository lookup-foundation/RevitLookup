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

using Avalonia.Input;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector.Members.Filters;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Tests.Explorer;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Members.Filters;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class MemberListStateTests
{
    [Test]
    public async Task ChangeOptions_NextWindow_HasSameOptionsWithoutKind(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var memberListState = (await desktop.RequestWindowAsync(cancellationToken)).Inspector.MemberList;

        // Act
        memberListState.HasFields = true;
        memberListState.HasStaticMembers = false;
        memberListState.IsReversed = true;
        memberListState.SelectedKind = memberListState.Kinds.Single(static kind => kind.Kind is MemberKind.Method);
        var nextState = new MemberListState(desktop.GetService<SettingsFile<MemberListSettings>>());

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(nextState.HasFields).IsTrue();
            await Assert.That(nextState.HasStaticMembers).IsFalse();
            await Assert.That(nextState.IsReversed).IsTrue();
            await Assert.That(nextState.IsAlphabetical).IsFalse();
            await Assert.That(nextState.SelectedKind.Kind).IsNull();
        }
    }

    [Test]
    public async Task Reset_ChangedOptions_StoresDefaults(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var memberListState = (await desktop.RequestWindowAsync(cancellationToken)).Inspector.MemberList;
        memberListState.HasMethodsWithParameters = true;
        memberListState.HasStaticMembers = false;

        // Act
        memberListState.ResetCommand.Execute(null);

        // Assert
        await Assert.That(memberListState.IsChanged).IsFalse();
        await Assert.That(desktop.GetService<SettingsFile<MemberListSettings>>().Current).IsEqualTo(new MemberListSettings());
    }

    [Test]
    public async Task ChangeOption_OtherOptionInOtherWindow_StoresBoth(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var firstWindow = await desktop.RequestWindowAsync(cancellationToken);
        firstWindow.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        var secondWindow = desktop.Windows[1];

        // Act
        firstWindow.Inspector.MemberList.HasFields = true;
        secondWindow.Inspector.MemberList.IsReversed = true;

        // Assert
        await Assert.That(secondWindow.Inspector.MemberList.HasFields).IsFalse();
        await Assert.That(desktop.GetService<SettingsFile<MemberListSettings>>().Current).IsEqualTo(new MemberListSettings { HasFields = true, IsReversed = true });
    }

    [Test]
    public async Task Reset_OptionOfOtherWindow_StoresDefaults(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var firstWindow = await desktop.RequestWindowAsync(cancellationToken);
        firstWindow.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        var secondWindow = desktop.Windows[1];
        firstWindow.Inspector.MemberList.HasFields = true;

        // Act
        secondWindow.Inspector.MemberList.ResetCommand.Execute(null);

        // Assert
        await Assert.That(firstWindow.Inspector.MemberList.HasFields).IsTrue();
        await Assert.That(desktop.GetService<SettingsFile<MemberListSettings>>().Current).IsEqualTo(new MemberListSettings());
    }

    [Test]
    public async Task Include_HiddenMember_PreservesSettings(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        await window.SearchAsync($"{desktop.Walls[0].Id}.IsWrappingAtLocationAllowed", cancellationToken);
        await window.WaitAsync(() => window.Inspector.MemberList.HasMethodsWithParameters, cancellationToken);

        // Assert
        await Assert.That(desktop.GetService<SettingsFile<MemberListSettings>>().Current.HasMethodsWithParameters).IsFalse();
    }

    [Test]
    public async Task OpenNewWindow_IncludedMember_HasSameOptions(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        await window.SearchAsync($"{desktop.Walls[0].Id}.IsWrappingAtLocationAllowed", cancellationToken);
        await window.WaitAsync(() => window.Inspector.MemberList.HasMethodsWithParameters, cancellationToken);
        window.RowList.SelectedItem = null;
        window.RowList.Focus();

        // Act
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);

        // Assert
        await Assert.That(desktop.Windows[1].Inspector.MemberList.HasMethodsWithParameters).IsTrue();
    }
}
