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
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CommunityToolkit.Mvvm.ComponentModel;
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
    private UpdateRelease? _publishedRelease;
    private string? _publishedStatus;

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
        Releases = MarkInstalled(_changelog);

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
    ///     Gets the published release and the releases of the last year in the changelog, from the latest one.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<Release> Releases { get; private set; }

    /// <inheritdoc />
    public void Dispose()
    {
        Update.PropertyChanged -= OnUpdatePropertyChanged;
    }

    private static string DescribeRuntime()
    {
        var runtime = $"{RuntimeInformation.FrameworkDescription}, {RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant()}";

        return RuntimeFeature.IsDynamicCodeSupported ? runtime : $"{runtime}, Native AOT";
    }

    private static IReadOnlyList<Release> MarkInstalled(IReadOnlyList<Release> releases)
    {
        return [.. releases.Take(1).Select(release => release with { Status = InstalledStatus }), .. releases.Skip(1)];
    }

    // A search and an installation have no release
    private void UpdateReleases()
    {
        var state = Update.State;
        if (state.Stage is UpdateStage.Checking or UpdateStage.Installing)
        {
            return;
        }

        // The changelog of the running version already contains an earlier release
        var release = _changelog.Any(entry => entry.Name == state.Release?.Name) ? null : state.Release;
        var status = state.Stage is UpdateStage.Latest ? InstalledStatus : AvailableStatus;
        if (release == _publishedRelease && (release is null || status == _publishedStatus))
        {
            return;
        }

        _publishedRelease = release;
        _publishedStatus = status;

        if (release is null)
        {
            Releases = MarkInstalled(_changelog);

            return;
        }

        var publishedRelease = new Release(release.Name, ReleaseNotes.Parse(release.Notes)) { Status = status };
        Releases = [publishedRelease, .. status is InstalledStatus ? _changelog : MarkInstalled(_changelog)];
    }

    private void OnUpdatePropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(UpdateViewModel.State))
        {
            UpdateReleases();
        }
    }
}
