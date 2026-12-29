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
using RevitLookup.Contracts.Updates;
using RevitLookup.Desktop.About.Releases;
using RevitLookup.Desktop.About.Updates;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.About;

/// <summary>
///     Represents the section with the version of RevitLookup, its update, and the notes of its releases.
/// </summary>
internal sealed partial class AboutViewModel : SectionViewModel, IDisposable
{
    private const string AvailableStatus = "Available";
    private const string InstalledStatus = "Installed";
    private const string RepositoryAddress = "https://github.com/lookup-foundation/RevitLookup";

    private readonly IReadOnlyList<Release> _changelog = ReleaseNotes.ReadChangelog();
    private readonly RevitSession _session;

    /// <summary>
    ///     Initializes a new instance of the <see cref="AboutViewModel" /> class.
    /// </summary>
    /// <param name="session">The session with the versions of Revit and RevitLookup.</param>
    /// <param name="update">The state of the update.</param>
    public AboutViewModel(RevitSession session, UpdateViewModel update) : base(Section.About)
    {
        _session = session;
        Update = update;
        Facts = [new AboutFact("Revit", session.RevitBuild is null ? session.RevitVersion : $"{session.RevitVersion}, build {session.RevitBuild}"), new AboutFact("Runtime", DescribeRuntime())];
        Releases = new ObservableCollection<Release>(_changelog);

        // The name of a release is its version for the latest Revit
        if (_changelog.FirstOrDefault(release => release.Name == session.ProductVersion) is { } installedRelease)
        {
            installedRelease.Status = InstalledStatus;
        }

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
    ///     Gets the environment of RevitLookup.
    /// </summary>
    public IReadOnlyList<AboutFact> Facts { get; }

    /// <summary>
    ///     Gets the text for a report about a problem.
    /// </summary>
    public string Report
    {
        get
        {
            IEnumerable<AboutFact> facts = [new("Version", _session.ProductVersion), .. Facts];
            if (Update.LastCheck is { } lastCheck)
            {
                facts = facts.Append(new AboutFact("Last check", lastCheck));
            }

            return string.Join(Environment.NewLine, facts.Select(fact => $"{fact.Name}: {fact.Value}"));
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
    ///     Gets the published releases from the latest one.
    /// </summary>
    /// <remarks>Until the first response of GitHub, the list contains the releases of the last year in the changelog.</remarks>
    public ObservableCollection<Release> Releases { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        Update.PropertyChanged -= OnUpdatePropertyChanged;
    }

    /// <summary>
    ///     Shows the notes of the latest release.
    /// </summary>
    public void ExpandLatestRelease()
    {
        Releases[0].IsExpanded = true;
    }

    private static string DescribeRuntime()
    {
        var runtime = $"{RuntimeInformation.FrameworkDescription}, {RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant()}";

        return RuntimeFeature.IsDynamicCodeSupported ? runtime : $"{runtime}, Native AOT";
    }

    // A search and an installation have no releases
    private void UpdateReleases()
    {
        if (Update.State.Releases is not { Count: > 0 } publishedReleases)
        {
            return;
        }

        Release[] releases = [.. publishedReleases.Select(FindRelease)];
        var installedRelease = publishedReleases.FirstOrDefault(release => release.Version == _session.ProductVersion);

        foreach (var (release, publishedRelease) in releases.Zip(publishedReleases))
        {
            release.Status = publishedRelease == installedRelease ? InstalledStatus
                : publishedRelease == Update.State.Release && Update.State.Stage is not UpdateStage.Latest ? AvailableStatus
                : null;
        }

        // A list without a common release is a new list for the person
        if (Releases.Any(static release => release.IsExpanded) && !releases.IntersectBy(Releases.Select(static release => release.Name), static release => release.Name).Any())
        {
            releases[0].IsExpanded = true;
        }

        ShowReleases(releases);
    }

    // The published text of a release has another layout than the same text in the changelog
    private Release FindRelease(UpdateRelease publishedRelease)
    {
        if (_changelog.FirstOrDefault(release => release.Name == publishedRelease.Name) is { } changelogRelease)
        {
            return changelogRelease;
        }

        var visibleRelease = Releases.FirstOrDefault(release => release.Name == publishedRelease.Name);

        return visibleRelease?.Notes == publishedRelease.Notes ? visibleRelease : new Release(publishedRelease.Name, publishedRelease.Notes) { IsExpanded = visibleRelease is { IsExpanded: true } };
    }

    // The view draws only the changed entries again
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
        }
    }
}
