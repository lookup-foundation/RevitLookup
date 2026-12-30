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
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Contracts.Updates.Installation;
using RevitLookup.Playground.GitHub.Settings;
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
    ///     Converts a <see cref="ModelSize" /> to the text about the elements of the project.
    /// </summary>
    public static readonly IValueConverter ModelSizeToContent = new FuncValueConverter<ModelSize, string>(static modelSize => modelSize is ModelSize.Empty ? "No building elements" : ProjectViewModel.CountElements(modelSize));

    /// <summary>
    ///     Converts the <see cref="ModelSize" /> of an open project to its icon, and <see langword="null" /> to the icon of the command that opens the project.
    /// </summary>
    public static readonly IValueConverter ModelSizeToIcon = new FuncValueConverter<ModelSize?, Symbol>(static modelSize => modelSize switch
    {
        null => Symbol.Add,
        ModelSize.Empty => Symbol.DocumentOnePage,
        ModelSize.Large => Symbol.City,
        _ => Symbol.Building
    });

    /// <summary>
    ///     Converts a delay to the text of its option.
    /// </summary>
    public static readonly IValueConverter DelayToText = new FuncValueConverter<TimeSpan, string>(static delay => delay switch
    {
        { Ticks: 0 } => "None",
        { TotalSeconds: >= 1 } => string.Create(CultureInfo.InvariantCulture, $"{delay.TotalSeconds:0} s"),
        _ => string.Create(CultureInfo.InvariantCulture, $"{delay.TotalMilliseconds:0} ms")
    });

    /// <summary>
    ///     Converts the number of the events to the text of its option.
    /// </summary>
    public static readonly IValueConverter CountToText = new FuncValueConverter<int, string>(static count => count.ToString("N0", CultureInfo.InvariantCulture));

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
    ///     Converts a <see cref="ResponseError" /> to the text of its option.
    /// </summary>
    public static readonly IValueConverter ResponseErrorToText = new FuncValueConverter<ResponseError, string>(static error => error switch
    {
        ResponseError.Connection => "No connection",
        ResponseError.RequestLimit => "Request limit",
        ResponseError.ServerError => "Server error",
        ResponseError.DamagedFile => "Damaged file",
        _ => $"{error}"
    });

    /// <summary>
    ///     Converts an <see cref="InstallationError" /> to the text of its option.
    /// </summary>
    public static readonly IValueConverter InstallationErrorToText = new FuncValueConverter<InstallationError, string>(static error => error switch
    {
        InstallationError.OtherPublisher => "Unknown publisher",
        InstallationError.AdministratorRights => "Declined rights",
        InstallationError.WindowsInstaller => "Installer error",
        _ => $"{error}"
    });
}
