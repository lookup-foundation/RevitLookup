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
using RevitLookup.Desktop.Inspector.Members.Filters;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Tests.Explorer;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Members.Filters;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class MemberListOptionsTests
{
    [Test]
    public async Task ChangeOptions_NextWindow_HasSameOptionsWithoutKind(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var options = (await desktop.RequestWindowAsync(cancellationToken)).Inspector.Options;

        // Act
        options.HasFields = true;
        options.HasStaticMembers = false;
        options.IsReversed = true;
        options.SelectedKind = options.Kinds.Single(static kind => kind.Kind is MemberKind.Method);
        var nextOptions = new MemberListOptions(desktop.GetService<SettingsFile<MemberListSettings>>());

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(nextOptions.HasFields).IsTrue();
            await Assert.That(nextOptions.HasStaticMembers).IsFalse();
            await Assert.That(nextOptions.IsReversed).IsTrue();
            await Assert.That(nextOptions.IsAlphabetical).IsFalse();
            await Assert.That(nextOptions.SelectedKind.Kind).IsNull();
        }
    }

    [Test]
    public async Task Reset_ChangedOptions_StoresDefaults(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var options = (await desktop.RequestWindowAsync(cancellationToken)).Inspector.Options;
        options.HasMethodsWithParameters = true;
        options.HasStaticMembers = false;

        // Act
        options.ResetCommand.Execute(null);

        // Assert
        await Assert.That(options.IsChanged).IsFalse();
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
        await window.WaitAsync(() => window.Inspector.Options.HasMethodsWithParameters, cancellationToken);

        // Assert
        await Assert.That(desktop.GetService<SettingsFile<MemberListSettings>>().Current.HasMethodsWithParameters).IsFalse();
    }
}
