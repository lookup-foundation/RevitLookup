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

using Bogus;

namespace RevitLookup.Playground.GitHub.Releases;

/// <summary>
///     Generates the changes of the emulated releases.
/// </summary>
/// <remarks>Every run generates the same changes. A change occurs in only one release.</remarks>
internal sealed class ReleaseChanges
{
    private static readonly string[] Introductions =
    [
        "A new release with improvements and bug fixes. Thank you for your reports.",
        "This release improves the window and corrects the bugs that you reported most often."
    ];

    private static readonly string[] Members =
    [
        "AssemblyInstance.GetMemberIds", "CompoundStructure.GetLayers", "Connector.GetMEPConnectorInfo", "CurtainGrid.GetPanelIds", "Dimension.Segments", "Document.GetWarnings",
        "Element.GetDependentElements", "Element.GetEntitySchemaGuids", "Element.GetGeneratingElementIds", "Element.GetMaterialArea", "ElementType.GetSimilarTypes", "FamilyInstance.GetReferenceByName",
        "FamilyManager.GetParameters", "HostObjAttributes.GetCompoundStructure", "ParameterFilterElement.GetElementFilter", "PlanViewRange.GetOffset", "Rebar.GetFullGeometryForView", "RevitLinkInstance.GetLinkDocument",
        "ScheduleDefinition.GetFilters", "Solid.ComputeCentroid", "SpatialElement.GetBoundarySegments", "TableData.GetSectionData", "View.GetTemplateParameterIds", "ViewSheet.GetAllPlacedViews"
    ];

    private static readonly string[] Commands = ["Compare", "Copy as JSON", "Copy value", "Open documentation", "Open in new window", "Select in Revit"];

    private static readonly string[] Places = ["the comparison", "the details", "the event monitor", "the list of modules", "the settings", "the table of members", "the tree"];

    private static readonly string[] Qualities = ["contrast", "keyboard navigation", "loading time", "memory usage"];

    private static readonly string[] Conditions = ["a closed document", "a family document", "a linked model", "a model with worksets", "an element without geometry", "an unplaced room"];

    private static readonly string[] Options = ["the date format", "the default size of the window", "the height of a row", "the icon of a deferred member", "the order of the settings"];

    private static readonly string[] Packages = ["Avalonia", "CommunityToolkit.Mvvm", "LookupEngine", "Microsoft.Extensions.Hosting", "Nice3point.Revit.Toolkit"];

    private static readonly string[] Bugs =
    [
        "the focus frame of a selected row in the dark theme", "the missing icon of a nested family", "the number of elements in the status bar", "the order of the categories in the tree",
        "the position of the window on a second screen", "the scroll position of the table after a refresh", "the search for a name with a space", "the shortcuts with a Cyrillic keyboard layout",
        "the text color of a disabled command", "the update while Revit is open", "the width of the columns after a restart"
    ];

    private static readonly string[] Features =
    [
        "**Color samples**. A color has a sample beside its code, for example `#FF7F00`. A click on the sample copies the code.",
        "**Comparison of two elements**. Select two elements and open **Compare**. The window shows the different members at the top and marks each changed value.",
        "**Event monitor**. The monitor lists the events of Revit, for example `DocumentChanged` and `ViewActivated`. Each event opens with its members and their values.",
        "**Geometry in the model**. A face, an edge, or a solid appears in the active view. The settings contain its color and its opacity.",
        "**Keyboard shortcuts**. Each command has a shortcut, and you can change it in the settings. The [wiki](https://github.com/lookup-foundation/RevitLookup/wiki) contains the complete list.",
        "**Search in values**. The search finds a member by its name and by its value. Type a part of the text, for example `Level`, and the table shows only the members that contain it."
    ];

    private readonly Faker _faker = new() { Random = new Randomizer(1) };
    private readonly Queue<string> _introductions;
    private readonly Queue<string> _features;
    private readonly Queue<string> _additions;
    private readonly Queue<string> _improvements;
    private readonly Queue<string> _options;
    private readonly Queue<string> _packages;
    private readonly Queue<string> _deferredMembers;
    private readonly Queue<string> _bugs;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ReleaseChanges" /> class.
    /// </summary>
    public ReleaseChanges()
    {
        var members = Shuffle(Members);

        _introductions = Shuffle(Introductions);
        _features = Shuffle(Features);
        _additions = Shuffle([.. Commands.Select(static command => $"the command **{command}** to the context menu"), .. Take(members, count: 12).Select(static member => $"support for `{member}`")]);
        _improvements = Shuffle([.. Qualities.SelectMany(static _ => Places, static (quality, place) => $"the {quality} of {place}")]);
        _options = Shuffle(Options);
        _packages = Shuffle(Packages);
        _bugs = Shuffle([.. Bugs, .. Take(members, count: 11).Select(member => $"the exception in `{member}` for {_faker.PickRandom(Conditions)}")]);
        _deferredMembers = members;
    }

    /// <summary>
    ///     Creates the first paragraph of the notes.
    /// </summary>
    /// <returns>The sentences about the complete release.</returns>
    public string CreateIntroduction() => _introductions.Dequeue();

    /// <summary>
    ///     Creates the description of a new feature.
    /// </summary>
    /// <returns>The name of the feature and a few sentences about it.</returns>
    public string Introduce() => _features.Dequeue();

    /// <summary>
    ///     Creates an addition.
    /// </summary>
    /// <returns>The line of the list.</returns>
    public string Add() => Report($"Added {_additions.Dequeue()}");

    /// <summary>
    ///     Creates an improvement.
    /// </summary>
    /// <returns>The line of the list.</returns>
    public string Improve() => Report($"Improved {_improvements.Dequeue()}");

    /// <summary>
    ///     Creates a change of the present behavior.
    /// </summary>
    /// <returns>The line of the list.</returns>
    public string Change() => Report($"Changed {_options.Dequeue()}");

    /// <summary>
    ///     Creates an update of a package.
    /// </summary>
    /// <returns>The line of the list.</returns>
    public string Update() => $"Updated `{_packages.Dequeue()}` to the latest version.";

    /// <summary>
    ///     Creates the removal of a member from the automatic evaluation.
    /// </summary>
    /// <returns>The line of the list.</returns>
    public string Disable() => Report($"Disabled the automatic evaluation of `{_deferredMembers.Dequeue()}`");

    /// <summary>
    ///     Creates the correction of a bug.
    /// </summary>
    /// <returns>The line of the list.</returns>
    public string Fix() => Report($"Fixed {_bugs.Dequeue()}");

    /// <summary>
    ///     Creates a list with a random number of changes of each kind.
    /// </summary>
    /// <param name="groups">The method that creates a change, and the smallest and the largest number of these changes.</param>
    /// <returns>The list in Markdown.</returns>
    public string CreateList(params (Func<string> CreateChange, int Minimum, int Maximum)[] groups)
    {
        return string.Join('\n', groups.SelectMany(group => Enumerable.Range(start: 0, _faker.Random.Int(group.Minimum, group.Maximum)).Select(_ => $"- {group.CreateChange()}")));
    }

    private Queue<string> Shuffle(string[] subjects)
    {
        return new Queue<string>(_faker.Random.Shuffle(subjects));
    }

    private static string[] Take(Queue<string> subjects, int count)
    {
        return [.. Enumerable.Range(start: 0, count).Select(_ => subjects.Dequeue())];
    }

    private string Report(string change)
    {
        return _faker.Random.Bool() ? $"{change} https://github.com/lookup-foundation/RevitLookup/issues/{_faker.Random.Int(min: 1, max: 500)}" : $"{change}.";
    }
}
