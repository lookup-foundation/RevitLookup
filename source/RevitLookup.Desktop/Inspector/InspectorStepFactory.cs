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

using Microsoft.Extensions.Logging;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Members.Filters;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Desktop.Inspector;

/// <summary>
///     Creates the steps of the breadcrumbs.
/// </summary>
/// <param name="objectReader">The requests to Revit.</param>
/// <param name="memberWriter">The writer of the new values.</param>
/// <param name="openObjects">The objects that the windows opened.</param>
/// <param name="pinnedMembers">The members that are first in the list of each object.</param>
/// <param name="generalSettings">The settings with the number of digits.</param>
/// <param name="memberTimes">The expected times of the members.</param>
/// <param name="session">The session with the open documents.</param>
/// <param name="timeProvider">The clock that measures the responses.</param>
/// <param name="logger">The logger of the failures in a list of members.</param>
internal sealed class InspectorStepFactory(ObjectReader objectReader, MemberWriter memberWriter, OpenObjects openObjects, SettingsFile<PinnedMembers> pinnedMembers, SettingsFile<GeneralSettings> generalSettings, MemberTimes memberTimes, RevitSession session, TimeProvider timeProvider, ILogger<MembersStep> logger)
{
    /// <summary>
    ///     An event that is raised when <see cref="IsWaiting" /> changes.
    /// </summary>
    public event EventHandler? IsWaitingChanged
    {
        add
        {
            objectReader.IsWaitingChanged += value;
            memberWriter.IsWaitingChanged += value;
        }
        remove
        {
            objectReader.IsWaitingChanged -= value;
            memberWriter.IsWaitingChanged -= value;
        }
    }

    /// <summary>
    ///     Gets a value indicating whether a request of the steps waits for the end of a dialog or a command in Revit.
    /// </summary>
    public bool IsWaiting => objectReader.IsWaiting || memberWriter.IsWaiting;

    /// <summary>
    ///     Creates the step that shows an object or a set.
    /// </summary>
    /// <param name="target">The object or the set.</param>
    /// <param name="memberList">The filter and the order of the members.</param>
    /// <param name="comparison">The layout and the filter of the sets.</param>
    /// <returns>The step without content.</returns>
    public InspectorStep Create(InspectorTarget target, MemberListState memberList, ComparisonState comparison)
    {
        return target switch
        {
            MembersTarget item => new MembersStep(item, objectReader, memberWriter, openObjects, memberList, pinnedMembers, generalSettings, memberTimes, session, timeProvider, logger),
            ItemsTarget objects when IsItemList(objects, comparison.Layout) => new ItemsStep(objects, objectReader, openObjects, session, timeProvider),
            ItemsTarget set => new ComparisonStep(set, objectReader, memberWriter, openObjects, comparison, memberList, pinnedMembers, generalSettings, session, timeProvider)
        };
    }

    /// <summary>
    ///     Determines whether a step can show a layout of the sets.
    /// </summary>
    /// <param name="step">The step.</param>
    /// <param name="layout">The layout.</param>
    /// <returns><see langword="true" /> if the step shows its target in the layout; <see langword="false" /> if the target requires a step of another class.</returns>
    public static bool HasLayout(InspectorStep step, ComparisonLayout layout)
    {
        return step.Target is not ItemsTarget target || step is ItemsStep == IsItemList(target, layout);
    }

    private static bool IsItemList(ItemsTarget target, ComparisonLayout layout)
    {
        return target.HasObjectList && layout is ComparisonLayout.List;
    }
}
