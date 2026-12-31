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

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LookupFoundation.UI.Avalonia.Icons;
using Microsoft.Extensions.Options;
using RevitLookup.Contracts.Updates;
using RevitLookup.Desktop.About.Releases;
using RevitLookup.Desktop.About.Updates;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Desktop.About;

/// <summary>
///     Represents the section with the version of RevitLookup, its update, and the notes of its releases.
/// </summary>
internal sealed partial class AboutViewModel : SectionViewModel, IDisposable
{
    private const string AvailableStatus = "Available";
    private const string InstalledStatus = "Installed";
    private const string RepositoryAddress = "https://github.com/lookup-foundation/RevitLookup";

    private readonly RevitSession _session;
    private IReadOnlyList<Release> _releases = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="AboutViewModel" /> class.
    /// </summary>
    /// <param name="session">The session with the versions of Revit and RevitLookup.</param>
    /// <param name="update">The state of the update.</param>
    /// <param name="productFolder">The folder of the product.</param>
    public AboutViewModel(RevitSession session, UpdateViewModel update, IOptions<ProductFolderOptions> productFolder) : base(Section.About)
    {
        _session = session;
        LogPath = productFolder.Value.LogPath;
        Update = update;

        UpdateReleases();
        update.PropertyChanged += OnUpdatePropertyChanged;
    }

    /// <summary>
    ///     Gets the state of the update.
    /// </summary>
    public UpdateViewModel Update { get; }

    /// <summary>
    ///     Gets the version of RevitLookup.
    /// </summary>
    public string VersionText => $"Version {_session.ProductVersion}";

    /// <summary>
    ///     Gets the version and the build of Revit.
    /// </summary>
    public string RevitVersion => _session.RevitBuild is null ? _session.RevitVersion : $"{_session.RevitVersion}, build {_session.RevitBuild}";

    /// <summary>
    ///     Gets the version of .NET that runs RevitLookup and the architecture of the process.
    /// </summary>
    public string Runtime { get; } = DescribeRuntime();

    /// <summary>
    ///     Gets the text for a report about a problem.
    /// </summary>
    public string Report
    {
        get
        {
            List<string> lines = [$"Version: {_session.ProductVersion}", $"Revit: {RevitVersion}", $"Runtime: {Runtime}"];
            if (Update.LastCheck is { } lastCheck)
            {
                lines.Add($"Last check: {lastCheck}");
            }

            return string.Join(Environment.NewLine, lines);
        }
    }

    /// <summary>
    ///     Gets the pages of RevitLookup.
    /// </summary>
    public IReadOnlyList<AboutLink> Links { get; } =
    [
        new("Documentation", Symbol.BookOpen, new Uri($"{RepositoryAddress}/wiki")),
        new("Report a Problem", Symbol.Bug, new Uri($"{RepositoryAddress}/issues/new/choose")),
        new("Source Code", Symbol.Code, new Uri(RepositoryAddress))
    ];

    /// <summary>
    ///     Gets the folder with the log files.
    /// </summary>
    public string LogPath { get; }

    /// <summary>
    ///     Gets the visible part of the published releases, from the latest one.
    /// </summary>
    /// <remarks>The releases come from GitHub. During a search and after a failed one, they are those of the last successful search.</remarks>
    public ObservableCollection<Release> Releases { get; } = [];

    /// <summary>
    ///     Gets a value indicating whether a release after the last visible one exists.
    /// </summary>
    public bool HasNextRelease => Releases.Count < _releases.Count;

    /// <summary>
    ///     Gets a value indicating whether the page waits for the first list of the releases.
    /// </summary>
    public bool IsLoading => _releases.Count == 0 && Update.State.Stage is not (UpdateStage.Latest or UpdateStage.Failed);

    /// <summary>
    ///     Gets a value indicating whether a search ended without a release.
    /// </summary>
    public bool HasNoReleases => _releases.Count == 0 && !IsLoading;

    /// <summary>
    ///     Gets the cause of the empty list.
    /// </summary>
    public string EmptyText => Update.State.Stage is UpdateStage.Failed ? $"{Update.Description}" : $"GitHub has no release for Revit {_session.RevitVersion}.";

    /// <summary>
    ///     Gets the page with all releases in the browser.
    /// </summary>
    public Uri ReleasesPage { get; } = new($"{RepositoryAddress}/releases");

    /// <inheritdoc />
    public void Dispose()
    {
        Update.PropertyChanged -= OnUpdatePropertyChanged;
    }

    /// <summary>
    ///     Adds the next release to <see cref="Releases" />, if there is one.
    /// </summary>
    public void ShowNextRelease()
    {
        if (HasNextRelease)
        {
            Releases.Add(_releases[Releases.Count]);
        }
    }

    private static string DescribeRuntime()
    {
        var runtime = $"{RuntimeInformation.FrameworkDescription}, {RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant()}";

        return RuntimeFeature.IsDynamicCodeSupported ? runtime : $"{runtime}, Native AOT";
    }

    private void UpdateReleases()
    {
        var publishedReleases = Update.State.Releases ?? [];

        Release[] releases = [.. publishedReleases.Select(publishedRelease => _releases.FirstOrDefault(release => release.Name == publishedRelease.Name && release.Notes == publishedRelease.Notes) ?? new Release(publishedRelease))];
        var installedRelease = publishedReleases.FirstOrDefault(release => release.Version == _session.ProductVersion);

        foreach (var (release, publishedRelease) in releases.Zip(publishedReleases))
        {
            release.Status = publishedRelease == installedRelease ? InstalledStatus
                : publishedRelease == Update.State.Release && Update.State.Stage is not UpdateStage.Latest && Update.HasLaterRelease ? AvailableStatus
                : null;
        }

        var visibleCount = Math.Max(Releases.Count, Array.FindLastIndex(releases, release => Releases.Any(visibleRelease => visibleRelease.Name == release.Name)) + 1);

        if (!HasNextRelease)
        {
            visibleCount++;
        }

        _releases = releases;
        ShowReleases([.. releases.Take(visibleCount)]);
    }

    private void ShowReleases(Release[] releases)
    {
        foreach (var release in Releases.Except(releases).ToArray())
        {
            Releases.Remove(release);
        }

        for (var index = 0; index < releases.Length; index++)
        {
            var currentIndex = Releases.IndexOf(releases[index]);
            if (currentIndex < 0)
            {
                Releases.Insert(index, releases[index]);
            }
            else if (currentIndex != index)
            {
                Releases.Move(currentIndex, index);
            }
        }
    }

    private void OnUpdatePropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(UpdateViewModel.State))
        {
            UpdateReleases();
            OnPropertyChanged(nameof(IsLoading));
            OnPropertyChanged(nameof(HasNoReleases));
            OnPropertyChanged(nameof(EmptyText));
        }
    }
}
