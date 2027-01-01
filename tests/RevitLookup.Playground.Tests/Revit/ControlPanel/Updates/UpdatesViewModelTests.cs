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

using RevitLookup.Desktop.Testing.Headless;
using RevitLookup.Playground.GitHub.Releases;
using RevitLookup.Playground.GitHub.Settings;
using RevitLookup.Playground.Revit.ControlPanel.Updates;
using RevitLookup.Playground.Revit.Model.Updates;
using RevitLookup.Testing.Timing;
using RevitLookup.Updates.Installation;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Tests.Revit.ControlPanel.Updates;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class UpdatesViewModelTests
{
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(5);

    [Test]
    [MethodDataSource(nameof(GetChanges))]
    public async Task PropertyChanged_Change_AnnouncesEveryChangedProperty(string name, Action<UpdatesViewModel> change, CancellationToken cancellationToken)
    {
        // Arrange
        await using var emulator = await EmulatorServices.StartAsync(cancellationToken);
        var viewModel = emulator.Get<UpdatesViewModel>();
        var previousValues = ReadValues(viewModel);
        var announcedNames = new HashSet<string?>();
        viewModel.PropertyChanged += (_, eventArgs) => announcedNames.Add(eventArgs.PropertyName);

        // Act
        change(viewModel);

        // Assert
        var changedNames = FindChangedNames(viewModel, previousValues);
        await Assert.That(changedNames).Contains(name);
        await Assert.That(changedNames.Except(announcedNames)).IsEmpty();
    }

    [Test]
    public async Task Restart_AnotherInstalledVersion_AnnouncesLoadedVersion(CancellationToken cancellationToken)
    {
        // Arrange
        await using var emulator = await EmulatorServices.StartAsync(cancellationToken);
        var viewModel = emulator.Get<UpdatesViewModel>();
        viewModel.InstalledVersion = ReleaseCatalog.NewVersion;
        var previousValues = ReadValues(viewModel);
        var announcedNames = new HashSet<string?>();
        viewModel.PropertyChanged += (_, eventArgs) => announcedNames.Add(eventArgs.PropertyName);

        // Act
        await viewModel.RestartCommand.ExecuteAsync(null);

        // Assert
        var changedNames = FindChangedNames(viewModel, previousValues);
        await Assert.That(viewModel.LoadedVersion).IsEqualTo(ReleaseCatalog.NewVersion);
        await Assert.That(changedNames.Except(announcedNames)).IsEmpty();
    }

    [Test]
    public async Task Constructor_SettingsOfServer_ShowsThem(CancellationToken cancellationToken)
    {
        // Arrange
        await using var emulator = await EmulatorServices.StartAsync(cancellationToken);
        emulator.GitHub.Settings = new GitHubSettings { HasNewVersion = true, Error = ResponseError.ServerError };

        // Act
        var viewModel = emulator.Get<UpdatesViewModel>();
        await Polling.WaitUntilAsync(() => viewModel.HasError, cancellationToken);

        // Assert
        await Assert.That(viewModel.Error).IsEqualTo(ResponseError.ServerError);
        await Assert.That(viewModel.LatestVersion).IsEqualTo(ReleaseCatalog.NewVersion);
    }

    [Test]
    public async Task Delay_ChangeBeforeResponseWithSettings_ReplacesSettingsOfServer(CancellationToken cancellationToken)
    {
        // Arrange
        await using var emulator = await EmulatorServices.StartAsync(cancellationToken);
        emulator.GitHub.Settings = new GitHubSettings { Error = ResponseError.ServerError };

        // Act
        var viewModel = emulator.Get<UpdatesViewModel>();
        viewModel.Delay = Duration;
        await Polling.WaitUntilAsync(() => emulator.GitHub.Settings.Delay == Duration, cancellationToken);

        // Assert
        await Assert.That(emulator.GitHub.Settings).IsEqualTo(new GitHubSettings { Delay = Duration });
        await Assert.That(viewModel.Delay).IsEqualTo(Duration);
        await Assert.That(viewModel.Error).IsEqualTo(ResponseError.None);
    }

    public static IEnumerable<Func<(string Name, Action<UpdatesViewModel> Change)>> GetChanges()
    {
        yield return () => (nameof(UpdatesViewModel.LatestVersion), static viewModel => viewModel.LatestVersion = ReleaseCatalog.NewVersion);
        yield return () => (nameof(UpdatesViewModel.Delay), static viewModel => viewModel.Delay = Duration);
        yield return () => (nameof(UpdatesViewModel.Error), static viewModel => viewModel.Error = ResponseError.ServerError);
        yield return () => (nameof(UpdatesViewModel.InstalledVersion), static viewModel => viewModel.InstalledVersion = ReleaseCatalog.NewVersion);
        yield return () => (nameof(UpdatesViewModel.InstallationKind), static viewModel => viewModel.InstallationKind = InstallationKind.Bundle);
        yield return () => (nameof(UpdatesViewModel.InstallationTime), static viewModel => viewModel.InstallationTime = Duration);
        yield return () => (nameof(UpdatesViewModel.InstallationError), static viewModel => viewModel.InstallationError = InstallationError.WindowsInstaller);
    }

    private static string[] FindChangedNames(UpdatesViewModel viewModel, Dictionary<string, object?> previousValues)
    {
        return [..ReadValues(viewModel).Where(value => !Equals(value.Value, previousValues[value.Key])).Select(static value => value.Key)];
    }

    private static Dictionary<string, object?> ReadValues(UpdatesViewModel viewModel)
    {
        return typeof(UpdatesViewModel).GetProperties().ToDictionary(static property => property.Name, property => property.GetValue(viewModel));
    }
}
