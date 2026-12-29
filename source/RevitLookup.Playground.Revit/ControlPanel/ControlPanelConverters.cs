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

using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Styling;
using RevitLookup.Contracts.Updates.Installation;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Sessions;
using RevitLookup.Playground.Revit.Updates;

namespace RevitLookup.Playground.Revit.ControlPanel;

/// <summary>
///     Contains the converters of the control panel.
/// </summary>
internal static class ControlPanelConverters
{
    /// <summary>
    ///     Converts a <see cref="ModelSize" /> to the text of its option.
    /// </summary>
    public static readonly IValueConverter ModelSizeToText = new FuncValueConverter<ModelSize, string>(static modelSize => modelSize switch
    {
        ModelSize.Empty => "Empty project",
        ModelSize.Medium => "Medium project",
        ModelSize.Large => "Large project",
        _ => $"{modelSize}"
    });

    /// <summary>
    ///     Converts the time of a response to the text of its option.
    /// </summary>
    public static readonly IValueConverter DurationToText = new FuncValueConverter<TimeSpan, string>(static duration => duration >= TimeSpan.FromSeconds(1)
        ? string.Create(CultureInfo.InvariantCulture, $"{duration.TotalSeconds:0} s")
        : string.Create(CultureInfo.InvariantCulture, $"{duration.TotalMilliseconds:0} ms"));

    /// <summary>
    ///     Converts the number of the events to the text of its option.
    /// </summary>
    public static readonly IValueConverter CountToText = new FuncValueConverter<int, string>(static count => count.ToString("N0", CultureInfo.InvariantCulture));

    /// <summary>
    ///     Converts a <see cref="ThemeOption" /> to its text.
    /// </summary>
    public static readonly IValueConverter ThemeOptionToText = new FuncValueConverter<ThemeOption, string>(static theme => theme switch
    {
        ThemeOption.System => "Sync with OS",
        _ => $"{theme}"
    });

    /// <summary>
    ///     Converts a <see cref="ThemeOption" /> to the <see cref="ThemeVariant" /> of the control panel.
    /// </summary>
    public static readonly IValueConverter ThemeOptionToVariant = new FuncValueConverter<ThemeOption, ThemeVariant>(static theme => theme switch
    {
        ThemeOption.Light => ThemeVariant.Light,
        ThemeOption.Dark => ThemeVariant.Dark,
        _ => ThemeVariant.Default
    });

    /// <summary>
    ///     Converts an <see cref="InstallationKind" /> to the text of its option.
    /// </summary>
    public static readonly IValueConverter InstallationKindToText = new FuncValueConverter<InstallationKind, string>(static kind => kind switch
    {
        InstallationKind.SingleUser => "Current user",
        InstallationKind.MultiUser => "All users",
        _ => $"{kind}"
    });

    /// <summary>
    ///     Converts an <see cref="UpdateErrorOption" /> to the text of its option.
    /// </summary>
    public static readonly IValueConverter UpdateErrorToText = new FuncValueConverter<UpdateErrorOption, string>(static error => error switch
    {
        UpdateErrorOption.DamagedFile => "Damaged file",
        UpdateErrorOption.OtherPublisher => "Other publisher",
        UpdateErrorOption.AdministratorRights => "Declined rights",
        _ => $"{error}"
    });
}
